using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Insurance claims (FR-51). Rules:
///  - A claim is made from a finalized invoice (Unpaid / Partially paid) that still has money to pay,
///    within the "Claim time limit" setting (days after the invoice was finalized).
///  - The policy must be the invoice patient's, Active, and valid on the invoice date, with a coverage %.
///  - The claim amount is worked out on the server (InsuranceCalculator): total x coverage %, capped by the
///    remaining coverage limit and by what is still to pay. The desk can claim less, never more.
///  - Only one open claim per invoice. An open claim holds its amount: desk / online payments can take only the rest.
///  - Status: Submitted -> Approved / Partially approved / Rejected -> Paid. Submitted can be withdrawn (Cancelled).
///  - Paid = the insurer's money is recorded as a Payment (method "Insurance") on the invoice, so the balance,
///    invoice status (Partially paid / Paid), receipts and the collection reports (Task 13) all include it.
///  - Every change locks the invoice row first (same lock as payments / refunds), and the policy row for a new claim.
///  - Every step is written to the Audit Log against the invoice (shows in the invoice History, Task 14),
///    and the claim row itself is audited automatically. The patient gets an SMS / email (Task 12) when the
///    insurer answers or pays (setting "Insurance.NotifyPatient", Task 15).
///  - Branch Manager: only claims of invoices of their branches.
/// </summary>
public class InsuranceClaimFacade : IInsuranceClaimFacade
{
    private const int ListSize = 500;
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    private readonly IInsuranceClaimRepository _repository;
    private readonly IInvoiceRepository _invoices;
    private readonly ISystemSettingFacade _settings;
    private readonly INotificationFacade _notifications;

    public InsuranceClaimFacade(IInsuranceClaimRepository repository, IInvoiceRepository invoices,
                                ISystemSettingFacade settings, INotificationFacade notifications)
    {
        _repository = repository;
        _invoices = invoices;
        _settings = settings;
        _notifications = notifications;
    }

    // ---------------- Basic CRUD (kept from the generated facade) ----------------

    public Task<InsuranceClaim?> GetByIdAsync(long insuranceClaimId) => _repository.GetByIdAsync(insuranceClaimId);
    public Task<IEnumerable<InsuranceClaim>> GetAllAsync() => _repository.GetAllAsync();
    public Task AddAsync(InsuranceClaim entity) => _repository.AddAsync(entity);
    public Task UpdateAsync(InsuranceClaim entity) => _repository.UpdateAsync(entity);
    public Task DeleteAsync(long insuranceClaimId) => _repository.DeleteAsync(insuranceClaimId);

    // ---------------- Viewer ----------------

    public async Task<InsuranceViewer> GetViewerAsync(BillingUser user, bool isAdmin, bool isBranchManager, bool isReceptionist)
    {
        var viewer = new InsuranceViewer
        {
            User = user,
            IsAdmin = isAdmin,
            IsBranchManager = isBranchManager,
            IsReceptionist = isReceptionist,
            IsBranchScoped = isBranchManager && !isAdmin && !isReceptionist
        };

        if (viewer.IsBranchScoped)
        {
            viewer.BranchIds = await _repository.GetActiveBranchIdsAsync(user.UserId);
        }

        return viewer;
    }

    // ---------------- Invoice screen ----------------

    public async Task<InvoiceInsuranceInfo> GetInvoiceInsuranceAsync(InvoiceDetails details)
    {
        var invoice = details.Invoice;
        var today = DateTime.Today;
        var info = new InvoiceInsuranceInfo
        {
            Claims = invoice.InsuranceClaims.OrderByDescending(c => c.InsuranceClaimId).ToList(),
            ClaimWindowDays = await ClaimWindowDaysAsync()
        };

        info.OpenClaim = info.Claims.FirstOrDefault(c => ClaimStatus.IsOpen(c.Status));
        info.CannotClaimReason = CannotClaim(invoice, details.Balance, info.OpenClaim, info.ClaimWindowDays, today);

        var policies = await _repository.GetPatientPoliciesAsync(invoice.PatientId);
        var serviceDate = InsuranceCalculator.ServiceDate(invoice);

        foreach (var policy in policies)
        {
            var reason = InsuranceCalculator.CannotUse(policy, invoice, serviceDate);

            if (reason is not null)
            {
                info.NotUsable.Add((InsuranceCalculator.ToView(policy, today), reason));
                continue;
            }

            var option = InsuranceCalculator.Option(policy, invoice, details.Balance, today);

            if (option.MaxClaim <= 0)
            {
                info.NotUsable.Add((option.Policy, option.Policy.Remaining is <= 0
                    ? "Coverage limit is used up."
                    : "Nothing left to claim on this invoice."));
                continue;
            }

            info.Options.Add(option);
        }

        return info;
    }

    // ---------------- Submit ----------------

    public async Task<InsuranceResult> SubmitAsync(long invoiceId, long insurancePolicyId, decimal? amount, string? note, InsuranceViewer viewer)
    {
        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (note is { Length: > InsuranceRules.MaxReasonLength })
        {
            return InsuranceResult.Fail($"Note can be at most {InsuranceRules.MaxReasonLength} characters.", invoiceId: invoiceId);
        }

        var windowDays = await ClaimWindowDaysAsync();

        var result = await SafeAsync(invoiceId, () => _invoices.RunInTransactionAsync(async () =>
        {
            var invoice = await _invoices.LockForUpdateAsync(invoiceId);

            if (invoice is null || !viewer.CanSee(invoice.BranchId))
            {
                return (InsuranceResult.Fail("Invoice not found.", invoiceId: invoiceId), (InsuranceClaim?)null);
            }

            var balance = BillingCalculator.Balance(invoice);
            var open = invoice.InsuranceClaims.FirstOrDefault(c => ClaimStatus.IsOpen(c.Status));
            var error = CannotClaim(invoice, balance, open, windowDays, DateTime.Today);

            if (error is not null) return (InsuranceResult.Fail(error, invoiceId: invoiceId), null);

            var policy = await _repository.LockPolicyAsync(insurancePolicyId);

            if (policy is null) return (InsuranceResult.Fail("Policy not found.", invoiceId: invoiceId), null);

            var cannotUse = InsuranceCalculator.CannotUse(policy, invoice, InsuranceCalculator.ServiceDate(invoice));
            if (cannotUse is not null) return (InsuranceResult.Fail(cannotUse, invoiceId: invoiceId), null);

            var option = InsuranceCalculator.Option(policy, invoice, balance, DateTime.Today);
            var claimAmount = amount.HasValue ? BillingCalculator.Money(amount.Value) : option.MaxClaim;

            if (option.MaxClaim <= 0)
            {
                return (InsuranceResult.Fail("Nothing can be claimed on this policy for this invoice (limit used up or nothing left to pay).", invoiceId: invoiceId), null);
            }

            if (claimAmount <= 0)
            {
                return (InsuranceResult.Fail("Claim amount must be more than 0.", invoiceId: invoiceId), null);
            }

            if (claimAmount > option.MaxClaim)
            {
                return (InsuranceResult.Fail($"Claim amount ({claimAmount:0.00}) is more than this policy allows ({option.MaxClaim:0.00}: {option.Explanation}).", invoiceId: invoiceId), null);
            }

            var now = DateTime.Now;
            var claim = new InsuranceClaim
            {
                ClaimNo = "TMP-" + Guid.NewGuid().ToString("N"),   // unique placeholder (36 chars), replaced below
                InvoiceId = invoice.InvoiceId,
                InsurancePolicyId = policy.InsurancePolicyId,
                ClaimedAmount = claimAmount,
                ApprovedAmount = 0,
                Status = ClaimStatus.Submitted,
                SubmittedAt = now,
                Notes = note
            };

            invoice.InsuranceClaims.Add(claim);
            await _invoices.SaveAsync();

            claim.ClaimNo = $"{InsuranceRules.ClaimPrefix}{now:yyyyMMdd}-{claim.InsuranceClaimId:D6}";

            Audit(invoice, InsuranceAudit.ClaimSubmitted, viewer.User, new
            {
                claim.InsuranceClaimId,
                claim.ClaimNo,
                Provider = policy.ProviderName,
                policy.PolicyNumber,
                CoveragePercent = option.Policy.CoveragePercent,
                Amount = claimAmount,
                MaxAllowed = option.MaxClaim,
                Note = note
            });
            await _invoices.SaveAsync();

            var patientDue = BillingCalculator.Balance(invoice).PatientDue;

            return (InsuranceResult.Ok(claim.InsuranceClaimId,
                $"Claim {claim.ClaimNo} submitted to {policy.ProviderName} for {claimAmount:0.00}. " +
                $"The patient now pays {patientDue:0.00}.", invoice.InvoiceId), (InsuranceClaim?)claim);
        }));

        return result.Result;
    }

    // ---------------- Insurer's answer ----------------

    public async Task<InsuranceResult> ApproveAsync(long claimId, decimal approvedAmount, string? note, InsuranceViewer viewer)
    {
        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (note is { Length: > InsuranceRules.MaxReasonLength })
        {
            return InsuranceResult.Fail($"Note can be at most {InsuranceRules.MaxReasonLength} characters.", claimId);
        }

        approvedAmount = BillingCalculator.Money(approvedAmount);

        return await ChangeAsync(claimId, viewer, (invoice, claim) =>
        {
            if (claim.Status != ClaimStatus.Submitted)
            {
                return $"Only a submitted claim can be approved (this one is {ClaimStatus.Label(claim.Status).ToLower()}).";
            }

            if (approvedAmount <= 0) return "Approved amount must be more than 0. If the insurer said no, use Reject.";
            if (approvedAmount > claim.ClaimedAmount) return $"Approved amount ({approvedAmount:0.00}) cannot be more than the claimed amount ({claim.ClaimedAmount:0.00}).";

            claim.ApprovedAmount = approvedAmount;
            claim.Status = approvedAmount == claim.ClaimedAmount ? ClaimStatus.Approved : ClaimStatus.PartiallyApproved;
            claim.Notes = note ?? claim.Notes;

            Audit(invoice, claim.Status == ClaimStatus.Approved ? InsuranceAudit.ClaimApproved : InsuranceAudit.ClaimPartiallyApproved,
                  viewer.User, new
                  {
                      claim.InsuranceClaimId,
                      claim.ClaimNo,
                      Claimed = claim.ClaimedAmount,
                      Amount = approvedAmount,
                      Note = note
                  });

            return null;
        }, claim => claim.Status == ClaimStatus.Approved
            ? $"Claim {claim.ClaimNo} approved for {claim.ApprovedAmount:0.00}. Record the insurer's payment when it arrives."
            : $"Claim {claim.ClaimNo} partly approved: {claim.ApprovedAmount:0.00} of {claim.ClaimedAmount:0.00}. The rest ({claim.ClaimedAmount - claim.ApprovedAmount:0.00}) is now due from the patient.");
    }

    public async Task<InsuranceResult> RejectAsync(long claimId, string? reason, InsuranceViewer viewer)
    {
        var error = CheckReason(reason, "rejecting");
        if (error is not null) return InsuranceResult.Fail(error, claimId);

        reason = reason!.Trim();

        return await ChangeAsync(claimId, viewer, (invoice, claim) =>
        {
            if (!ClaimStatus.IsOpen(claim.Status))
            {
                return $"This claim is already {ClaimStatus.Label(claim.Status).ToLower()}.";
            }

            var old = claim.Status;
            claim.Status = ClaimStatus.Rejected;
            claim.ApprovedAmount = 0;
            claim.Notes = reason;

            Audit(invoice, InsuranceAudit.ClaimRejected, viewer.User, new
            {
                claim.InsuranceClaimId,
                claim.ClaimNo,
                OldStatus = old,
                Amount = claim.ClaimedAmount,
                Reason = reason
            });

            return null;
        }, claim => $"Claim {claim.ClaimNo} rejected. The full balance is now due from the patient.");
    }

    public async Task<InsuranceResult> CancelAsync(long claimId, string? reason, InsuranceViewer viewer)
    {
        var error = CheckReason(reason, "withdrawing");
        if (error is not null) return InsuranceResult.Fail(error, claimId);

        reason = reason!.Trim();

        return await ChangeAsync(claimId, viewer, (invoice, claim) =>
        {
            if (claim.Status != ClaimStatus.Submitted)
            {
                return "Only a claim the insurer has not answered yet (Submitted) can be withdrawn.";
            }

            claim.Status = ClaimStatus.Cancelled;
            claim.Notes = reason;

            Audit(invoice, InsuranceAudit.ClaimCancelled, viewer.User, new
            {
                claim.InsuranceClaimId,
                claim.ClaimNo,
                Amount = claim.ClaimedAmount,
                Reason = reason
            });

            return null;
        }, claim => $"Claim {claim.ClaimNo} withdrawn. You can make a new claim for this invoice.", notify: false);
    }

    // ---------------- Settlement ----------------

    public async Task<InsuranceResult> SettleAsync(long claimId, decimal amount, string? reference, string? idempotencyKey, InsuranceViewer viewer)
    {
        reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();

        if (reference is { Length: > InsuranceRules.MaxReferenceLength })
        {
            return InsuranceResult.Fail($"Reference can be at most {InsuranceRules.MaxReferenceLength} characters.", claimId);
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 150)
        {
            return InsuranceResult.Fail("This form has expired. Open the claim again and retry.", claimId);
        }

        amount = BillingCalculator.Money(amount);

        return await ChangeAsync(claimId, viewer, (invoice, claim) =>
        {
            // Same form sent twice (double click, refresh): the first one was already saved, nothing more to do.
            if (invoice.Payments.Any(p => p.IdempotencyKey == idempotencyKey))
            {
                return claim.Status == ClaimStatus.Paid ? null : "This form was already used. Open the claim again.";
            }

            if (!ClaimStatus.IsApproved(claim.Status))
            {
                return claim.Status == ClaimStatus.Submitted
                    ? "Record the insurer's approval first, then the payment."
                    : $"This claim is {ClaimStatus.Label(claim.Status).ToLower()}. No payment can be recorded.";
            }

            if (invoice.Status == InvoiceStatus.Cancelled) return "This invoice is cancelled.";

            var outstanding = BillingCalculator.Balance(invoice).Outstanding;

            if (amount <= 0) return "Amount must be more than 0.";
            if (amount > claim.ApprovedAmount) return $"Amount ({amount:0.00}) is more than the approved amount ({claim.ApprovedAmount:0.00}).";
            if (amount > outstanding) return $"Amount ({amount:0.00}) is more than what is still outstanding on the invoice ({outstanding:0.00}).";

            var now = DateTime.Now;
            var approved = claim.ApprovedAmount;

            invoice.Payments.Add(new Payment
            {
                InvoiceId = invoice.InvoiceId,
                Amount = amount,
                Currency = PaymentRules.Currency,
                PaymentMethod = PaymentMethod.Insurance,
                GatewayName = Cut(claim.InsurancePolicy.ProviderName, 100),
                GatewayTxnId = claim.ClaimNo,          // links the payment to the claim
                IdempotencyKey = idempotencyKey,
                Status = PaymentStatus.Successful,
                PaidAt = now,
                VerifiedAt = now,
                CreatedAt = now
            });

            // Paid claim: ApprovedAmount = what the insurer really paid (if less than approved, the rest is the patient's).
            claim.ApprovedAmount = amount;
            claim.Status = ClaimStatus.Paid;
            claim.SettledAt = now;
            if (reference is not null) claim.Notes = $"Insurer ref: {reference}";

            RefreshInvoiceStatus(invoice);

            Audit(invoice, InsuranceAudit.ClaimPaid, viewer.User, new
            {
                claim.InsuranceClaimId,
                claim.ClaimNo,
                Approved = approved,
                Amount = amount,
                Method = PaymentMethod.Insurance,
                Reference = reference,
                NewStatus = invoice.Status
            });

            return null;
        }, claim => $"Insurer payment for claim {claim.ClaimNo} recorded ({claim.ApprovedAmount:0.00}). The invoice balance is updated.");
    }

    // ---------------- Read ----------------

    public async Task<ClaimDetails?> GetDetailsAsync(long claimId, InsuranceViewer viewer)
    {
        var claim = await _repository.GetDetailsAsync(claimId);

        if (claim is null || !viewer.CanSee(claim.Invoice.BranchId)) return null;

        var audits = await _invoices.GetAuditsAsync(claim.InvoiceId);
        var id = claim.InsuranceClaimId.ToString();

        return new ClaimDetails
        {
            Claim = claim,
            Balance = BillingCalculator.Balance(claim.Invoice),
            CoveragePercent = InsuranceRules.ReadCoveragePercent(claim.InsurancePolicy.CoverageDetails),
            Settlements = claim.Invoice.Payments
                .Where(p => p.PaymentMethod == PaymentMethod.Insurance && p.GatewayTxnId == claim.ClaimNo)
                .OrderBy(p => p.PaymentId)
                .ToList(),
            History = audits
                .Where(a => a.Action.StartsWith("InsuranceClaim") && ReadString(a.NewValues, "InsuranceClaimId") == id)
                .Select(History)
                .ToList()
        };
    }

    public async Task<ClaimSummary> SearchAsync(InsuranceViewer viewer, string? status, string? text, DateTime? from, DateTime? to)
    {
        var list = await _repository.SearchAsync(ClaimStatus.All.Contains(status) ? status : null, text, from, to, viewer.Branches, ListSize + 1);

        var summary = new ClaimSummary
        {
            Truncated = list.Count > ListSize,
            Claims = list.Take(ListSize).ToList()
        };

        summary.ByStatus = ClaimStatus.All
            .Select(s => Row(ClaimStatus.Label(s), summary.Claims.Where(c => c.Status == s)))
            .Where(r => r.Count > 0)
            .ToList();

        summary.ByProvider = summary.Claims
            .GroupBy(c => c.InsurancePolicy.ProviderName)
            .Select(g => Row(g.Key, g))
            .OrderByDescending(r => r.Claimed)
            .ToList();

        summary.TotalClaimed = summary.Claims.Where(c => c.Status != ClaimStatus.Cancelled).Sum(c => c.ClaimedAmount);
        summary.TotalApproved = summary.Claims.Where(c => ClaimStatus.IsApproved(c.Status) || c.Status == ClaimStatus.Paid).Sum(c => c.ApprovedAmount);
        summary.TotalPaid = summary.Claims.Where(c => c.Status == ClaimStatus.Paid).Sum(c => c.ApprovedAmount);

        return summary;
    }

    public async Task<ReportTable> ExportTableAsync(InsuranceViewer viewer, string? status, string? text, DateTime? from, DateTime? to, string format)
    {
        var summary = await SearchAsync(viewer, status, text, from, to);

        var table = new ReportTable
        {
            Title = "Insurance Claims",
            FileName = $"insurance-claims-{DateTime.Now:yyyyMMdd-HHmm}",
            Truncated = summary.Truncated,
            Columns =
            {
                new ReportColumn("Claim No", false, 1.3f), new ReportColumn("Submitted", false, 0.9f),
                new ReportColumn("Invoice No", false, 1.3f), new ReportColumn("Patient", false, 1.4f),
                new ReportColumn("Branch", false, 1f), new ReportColumn("Provider", false, 1.3f),
                new ReportColumn("Policy No", false, 1.1f), new ReportColumn("Status", false, 1f),
                new ReportColumn("Claimed", true, 0.9f), new ReportColumn("Approved / Paid", true, 0.9f)
            }
        };

        table.Subtitle.Add($"Status: {(ClaimStatus.All.Contains(status) ? ClaimStatus.Label(status!) : "All")}" +
                           (from.HasValue ? $" · From {from:dd MMM yyyy}" : "") +
                           (to.HasValue ? $" · To {to:dd MMM yyyy}" : "") +
                           (string.IsNullOrWhiteSpace(text) ? "" : $" · Search \"{text.Trim()}\""));
        if (viewer.IsBranchScoped) table.Subtitle.Add("Only the branches given to you.");
        table.Subtitle.Add("Approved / Paid = approved amount, or the amount the insurer paid for Paid claims.");

        foreach (var c in summary.Claims)
        {
            table.Rows.Add(new[]
            {
                c.ClaimNo, c.SubmittedAt?.ToString("dd MMM yyyy") ?? "", c.Invoice.InvoiceNo,
                $"{c.Invoice.Patient.FullName} ({c.Invoice.Patient.PatientNo})", c.Invoice.Branch?.BranchName ?? "",
                c.InsurancePolicy.ProviderName, c.InsurancePolicy.PolicyNumber, ClaimStatus.Label(c.Status),
                Money(c.ClaimedAmount), Money(c.ApprovedAmount)
            });
        }

        table.TotalRow = new[]
        {
            "Total", "", "", $"{summary.Claims.Count} claims", "", "", "", "",
            Money(summary.TotalClaimed), Money(summary.TotalApproved)
        };

        _invoices.Add(new AuditLog
        {
            UserId = viewer.User.UserId,
            Action = InsuranceAudit.ClaimsExported,
            EntityName = nameof(InsuranceClaim),
            NewValues = JsonSerializer.Serialize(new
            {
                Format = format, Status = status, Search = text, From = from, To = to,
                Rows = table.Rows.Count, By = viewer.User.UserName
            }),
            IPAddress = viewer.User.IpAddress is { Length: > 45 } ip ? ip[..45] : viewer.User.IpAddress,
            CreatedAt = DateTime.Now
        });
        await _invoices.SaveAsync();

        return table;
    }

    public Task<List<InsuranceClaim>> GetForPatientAsync(int patientId) => _repository.GetForPatientAsync(patientId);

    public async Task<int> CountOpenAsync(InsuranceViewer viewer)
    {
        var list = await _repository.SearchAsync(null, null, null, null, viewer.Branches, ListSize);
        return list.Count(c => ClaimStatus.IsOpen(c.Status));
    }

    // ---------------- Helpers ----------------

    private async Task<int> ClaimWindowDaysAsync()
        => Math.Clamp(await _settings.GetIntAsync(SettingKeys.InsuranceClaimWindowDays), 1, InsuranceRules.MaxClaimWindowDays);

    // Why no claim can be made on this invoice now (null = it can).
    private static string? CannotClaim(Invoice invoice, InvoiceBalance balance, InsuranceClaim? open, int windowDays, DateTime today)
    {
        if (invoice.Status == InvoiceStatus.Cancelled) return "This invoice is cancelled.";
        if (!InvoiceStatus.IsFinalized(invoice.Status)) return "Finalize the invoice first, then make the insurance claim.";
        if (open is not null) return $"Claim {open.ClaimNo} is still open ({ClaimStatus.Label(open.Status).ToLower()}). Finish or withdraw it first.";
        if (balance.Outstanding <= 0) return "Nothing is left to pay on this invoice.";
        if (balance.PatientDue <= 0) return "Nothing is left to claim on this invoice.";

        var finalized = (invoice.FinalizedAt ?? invoice.IssuedAt).Date;
        if (finalized.AddDays(windowDays) < today.Date)
        {
            return $"Claims must be made within {windowDays} days of the invoice ({finalized:dd MMM yyyy}). The time limit has passed.";
        }

        return null;
    }

    // Loads + locks the claim's invoice, runs the change, saves, then tells the patient.
    private async Task<InsuranceResult> ChangeAsync(long claimId, InsuranceViewer viewer,
                                                    Func<Invoice, InsuranceClaim, string?> change,
                                                    Func<InsuranceClaim, string> message,
                                                    bool notify = true)
    {
        var invoiceId = await _repository.FindInvoiceIdAsync(claimId);
        if (invoiceId is null) return InsuranceResult.Fail("Claim not found.", claimId);

        var result = await SafeAsync(invoiceId.Value, () => _invoices.RunInTransactionAsync(async () =>
        {
            var invoice = await _invoices.LockForUpdateAsync(invoiceId.Value);
            var claim = invoice?.InsuranceClaims.FirstOrDefault(c => c.InsuranceClaimId == claimId);

            if (invoice is null || claim is null || !viewer.CanSee(invoice.BranchId))
            {
                return (InsuranceResult.Fail("Claim not found.", claimId), (InsuranceClaim?)null);
            }

            // Provider name is needed for the insurer payment row.
            await _invoices.LoadPolicyAsync(claim);

            var oldStatus = claim.Status;
            var error = change(invoice, claim);

            if (error is not null) return (InsuranceResult.Fail(error, claimId, invoice.InvoiceId), null);

            await _invoices.SaveAsync();

            // Nothing changed (same form sent twice): no new message to the patient.
            var changed = claim.Status != oldStatus;
            return (InsuranceResult.Ok(claimId, message(claim), invoice.InvoiceId), changed ? claim : null);
        }));

        if (result.Result.Success && notify && result.Claim is not null)
        {
            await NotifyPatientAsync(result.Claim.InsuranceClaimId);
        }

        return result.Result;
    }

    private async Task NotifyPatientAsync(long claimId)
    {
        try
        {
            if (!await _settings.GetBoolAsync(SettingKeys.InsuranceNotifyPatient)) return;

            var claim = await _repository.GetDetailsAsync(claimId);
            if (claim is null) return;

            var amount = claim.Status == ClaimStatus.Rejected ? claim.ClaimedAmount : claim.ApprovedAmount;

            var values = new Dictionary<string, string?>
            {
                [NotificationPlaceholder.ClaimNo] = claim.ClaimNo,
                [NotificationPlaceholder.ClaimStatus] = ClaimStatus.Label(claim.Status).ToLower(),
                [NotificationPlaceholder.InsuranceProvider] = claim.InsurancePolicy.ProviderName,
                [NotificationPlaceholder.InvoiceNo] = claim.Invoice.InvoiceNo,
                [NotificationPlaceholder.Amount] = $"{PaymentRules.Currency} {amount.ToString("#,##0.00", Culture)}",
                [NotificationPlaceholder.Date] = DateTime.Now.ToString(NotificationRules.DateFormat, Culture),
                [NotificationPlaceholder.BranchName] = claim.Invoice.Branch?.BranchName,
                [NotificationPlaceholder.BranchPhone] = claim.Invoice.Branch?.Phone
            };

            await _notifications.QueueForPatientAsync(NotificationType.InsuranceClaimUpdated, claim.InsurancePolicy.PatientId,
                                                      values, $"CLM{claim.InsuranceClaimId}-{claim.Status}");
        }
        catch
        {
            // A notification problem must never undo the claim. The delivery log shows failures.
        }
    }

    private static void RefreshInvoiceStatus(Invoice invoice)
    {
        if (!InvoiceStatus.IsFinalized(invoice.Status)) return;

        var balance = BillingCalculator.Balance(invoice);
        invoice.Status = BillingCalculator.PaymentStatusFor(balance.Total, balance.Paid, balance.Refunded);
    }

    private void Audit(Invoice invoice, string action, BillingUser user, object values)
    {
        var data = JsonSerializer.SerializeToNode(values)!.AsObject();
        data["By"] = user.UserName;
        data[AuditRules.BranchKey] = invoice.BranchId;

        _invoices.Add(new AuditLog
        {
            UserId = user.UserId,
            Action = action,
            EntityName = nameof(Invoice),
            EntityId = invoice.InvoiceId.ToString(),
            NewValues = data.ToJsonString(),
            IPAddress = user.IpAddress is { Length: > 45 } ip ? ip[..45] : user.IpAddress,
            CreatedAt = DateTime.Now
        });
    }

    private static string? CheckReason(string? reason, string forWhat)
    {
        var length = reason?.Trim().Length ?? 0;

        if (length < InsuranceRules.MinReasonLength || length > InsuranceRules.MaxReasonLength)
        {
            return $"Write the reason for {forWhat} ({InsuranceRules.MinReasonLength} to {InsuranceRules.MaxReasonLength} characters).";
        }

        return null;
    }

    // Claim history line, read from an AuditLog row of the invoice. Also used by the invoice History box.
    public static InvoiceHistoryEntry History(AuditLog audit)
    {
        var json = audit.NewValues;
        var no = ReadString(json, "ClaimNo") ?? "";
        var amount = ReadString(json, "Amount");
        var reason = ReadString(json, "Reason");
        var note = ReadString(json, "Note");
        var reference = ReadString(json, "Reference");

        var (label, text) = audit.Action switch
        {
            InsuranceAudit.ClaimSubmitted => ("Insurance claim submitted", $"{no} - {ReadString(json, "Provider")} - {amount}" + Suffix(note)),
            InsuranceAudit.ClaimApproved => ("Insurance claim approved", $"{no} - {amount}" + Suffix(note)),
            InsuranceAudit.ClaimPartiallyApproved => ("Insurance claim partly approved", $"{no} - {amount} of {ReadString(json, "Claimed")}" + Suffix(note)),
            InsuranceAudit.ClaimRejected => ("Insurance claim rejected", no + Suffix(reason)),
            InsuranceAudit.ClaimCancelled => ("Insurance claim withdrawn", no + Suffix(reason)),
            InsuranceAudit.ClaimPaid => ("Insurance payment received", $"{no} - {amount}" + Suffix(reference is null ? null : "ref " + reference)),
            _ => (audit.Action, "")
        };

        return new InvoiceHistoryEntry
        {
            At = audit.CreatedAt,
            Action = label,
            By = ReadString(json, "By") ?? "",
            Text = text
        };
    }

    private static string Suffix(string? text) => string.IsNullOrWhiteSpace(text) ? "" : " - " + text;

    // Reads one value from the audit JSON as text. Money values come back as "1250.00", ids as "12".
    private static string? ReadString(string? json, string name)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            var node = JsonNode.Parse(json)?[name];
            if (node is null) return null;

            return node.GetValueKind() switch
            {
                JsonValueKind.String => node.GetValue<string>(),
                JsonValueKind.Number when name.EndsWith("Id") => node.ToJsonString(),
                JsonValueKind.Number => node.GetValue<decimal>().ToString("0.00", CultureInfo.InvariantCulture),
                JsonValueKind.Null => null,
                _ => node.ToJsonString()
            };
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static ClaimSummaryRow Row(string name, IEnumerable<InsuranceClaim> claims)
    {
        var list = claims.ToList();

        return new ClaimSummaryRow
        {
            Name = name,
            Count = list.Count,
            Claimed = list.Where(c => c.Status != ClaimStatus.Cancelled).Sum(c => c.ClaimedAmount),
            Approved = list.Where(c => ClaimStatus.IsApproved(c.Status) || c.Status == ClaimStatus.Paid).Sum(c => c.ApprovedAmount),
            Paid = list.Where(c => c.Status == ClaimStatus.Paid).Sum(c => c.ApprovedAmount)
        };
    }

    private static string Money(decimal value) => value.ToString("#,##0.00", CultureInfo.InvariantCulture);

    private static string Cut(string text, int max) => text.Length > max ? text[..max] : text;

    private static async Task<(InsuranceResult Result, InsuranceClaim? Claim)> SafeAsync(
        long invoiceId, Func<Task<(InsuranceResult, InsuranceClaim?)>> action)
    {
        try
        {
            return await action();
        }
        catch (DbUpdateConcurrencyException)
        {
            return (InsuranceResult.Fail("This invoice was changed by someone else at the same time. Please reload and try again.", invoiceId: invoiceId), null);
        }
        catch (DbUpdateException)
        {
            return (InsuranceResult.Fail("Could not save. Please try again.", invoiceId: invoiceId), null);
        }
    }
}
