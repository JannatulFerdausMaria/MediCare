using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Threading.Tasks;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Billing &amp; Invoice engine (FR-45, FR-46, BR-18).
/// Rules:
///  - An invoice belongs to one appointment (and its consultation when there is one). Only one open or
///    finalized invoice per appointment: the appointment row is locked while the invoice is made.
///  - Draft: add items from the branch price list, the consultation fee, or typed charges (medicine, test ...).
///    Every change locks the invoice row first. All totals are calculated on the server (BillingCalculator).
///  - Discount: the user's role has a limit (percent of the subtotal). Within the limit it is applied at once.
///    Above it the invoice waits (PendingApproval, locked) until a Branch Manager / Admin approves or rejects.
///    The requester cannot approve their own request. Every step is written to AuditLog with the reason.
///  - Finalize: at least one item. Locked after that (status Unpaid, or Paid when the total is 0).
///  - Cancel: never deleted. Reason in AuditLog. A finalized invoice can be cancelled only by an approver and
///    only when nothing has been paid (refund the payments first: PaymentFacade, Task 11).
/// </summary>
public class InvoiceFacade : IInvoiceFacade
{
    private readonly IInvoiceRepository _repository;

    public InvoiceFacade(IInvoiceRepository repository)
    {
        _repository = repository;
    }

    // ---------------- Basic CRUD (kept from the generated facade) ----------------

    public Task<Invoice?> GetByIdAsync(long invoiceId) => _repository.GetByIdAsync(invoiceId);
    public Task<IEnumerable<Invoice>> GetAllAsync() => _repository.GetAllAsync();
    public Task AddAsync(Invoice entity) => _repository.AddAsync(entity);
    public Task UpdateAsync(Invoice entity) => _repository.UpdateAsync(entity);
    public Task DeleteAsync(long invoiceId) => _repository.DeleteAsync(invoiceId);

    // ---------------- Create ----------------

    public async Task<BillingResult> CreateForAppointmentAsync(long appointmentId, BillingUser user)
    {
        var taxPercent = await GetTaxPercentAsync();

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var locked = await _repository.LockAppointmentAsync(appointmentId);

            if (locked is null)
            {
                return BillingResult.Fail("Appointment not found.");
            }

            var existing = (await _repository.GetByAppointmentAsync(appointmentId))
                .FirstOrDefault(i => i.Status != InvoiceStatus.Cancelled);

            if (existing is not null)
            {
                return BillingResult.Ok(existing, $"This visit already has invoice {existing.InvoiceNo}.");
            }

            if (!BillingRules.BillableAppointmentStatus.Contains(locked.Status))
            {
                return BillingResult.Fail($"A {locked.Status} appointment cannot be billed.");
            }

            var appointment = await _repository.GetAppointmentAsync(appointmentId);
            var branchId = appointment?.ScheduleSlot?.DoctorBranchDepartment?.BranchDepartment?.BranchId;

            if (appointment is null || branchId is null)
            {
                return BillingResult.Fail("The branch of this appointment was not found.");
            }

            var consultation = await _repository.GetConsultationByAppointmentAsync(appointmentId);
            var now = DateTime.Now;

            var invoice = new Invoice
            {
                InvoiceNo = "TMP-" + Guid.NewGuid().ToString("N"),   // unique placeholder (36 chars), replaced below
                PatientId = appointment.PatientId,
                BranchId = branchId.Value,
                AppointmentId = appointment.AppointmentId,
                ConsultationId = consultation?.ConsultationId,
                Status = InvoiceStatus.Draft,
                IssuedAt = now
            };

            _repository.Add(invoice);
            await _repository.SaveAsync();   // gives the id

            invoice.InvoiceNo = $"{BillingRules.NumberPrefix}{now:yyyyMMdd}-{invoice.InvoiceId:D6}";

            var fee = ConsultationFee(appointment);

            if (fee > 0)
            {
                var item = ConsultationItem(invoice.InvoiceId, appointment, fee);
                invoice.InvoiceItems.Add(item);
                _repository.Add(item);
            }

            BillingCalculator.Recalculate(invoice, invoice.InvoiceItems.ToList(), 0, taxPercent);

            Audit(invoice, BillingAudit.Created, user, new
            {
                invoice.InvoiceNo,
                appointment.AppointmentNo,
                invoice.ConsultationId,
                ConsultationFee = fee
            });

            await _repository.SaveAsync();

            return BillingResult.Ok(invoice, $"Invoice {invoice.InvoiceNo} started. Add the other charges, then Finalize.");
        }));
    }

    // ---------------- Read ----------------

    public async Task<InvoiceDetails?> GetDetailsAsync(long invoiceId)
    {
        var invoice = await _repository.GetDetailsAsync(invoiceId);

        if (invoice is null)
        {
            return null;
        }

        var audits = await _repository.GetAuditsAsync(invoiceId);

        var details = new InvoiceDetails
        {
            Invoice = invoice,
            Items = invoice.InvoiceItems.OrderBy(i => i.InvoiceItemId).ToList(),
            Balance = BillingCalculator.Balance(invoice),
            History = audits.Select(History).ToList()
        };

        // Tax % shown on the screen: current setting while it can still change, otherwise what was charged.
        var taxable = details.Items.Where(i => InvoiceItemType.IsTaxable(i.ItemType)).ToList();
        var taxableBase = taxable.Sum(i => BillingCalculator.Gross(i) - i.DiscountAmount);
        var open = invoice.Status is InvoiceStatus.Draft or InvoiceStatus.PendingApproval;

        details.TaxPercent = open || taxableBase == 0
            ? await GetTaxPercentAsync()
            : BillingCalculator.Percent(taxable.Sum(i => i.TaxAmount), taxableBase);

        if (invoice.Status == InvoiceStatus.PendingApproval)
        {
            details.PendingDiscount = ReadRequest(audits.FirstOrDefault(a => a.Action == BillingAudit.DiscountRequested));
        }

        if (invoice.Status == InvoiceStatus.Cancelled)
        {
            details.CancelReason = ReadString(audits.FirstOrDefault(a => a.Action == BillingAudit.Cancelled)?.NewValues, "Reason");
        }

        return details;
    }

    public Task<List<Invoice>> SearchAsync(DateTime? date, string? status, string? text, int? branchId)
        => _repository.SearchAsync(date, status, text, branchId);

    public Task<List<Invoice>> GetForPatientAsync(int patientId, bool finalizedOnly)
        => _repository.GetByPatientAsync(patientId, finalizedOnly);

    public Task<List<Appointment>> GetAppointmentsToBillAsync(DateTime date, int? branchId)
        => _repository.GetAppointmentsForBillingAsync(date, BillingRules.BillableAppointmentStatus, branchId);

    public Task<List<BranchService>> GetServicesForBranchAsync(int branchId)
        => _repository.GetActiveServicesAsync(branchId);

    // ---------------- Items ----------------

    public async Task<BillingResult> AddServiceAsync(long invoiceId, int branchServiceId, decimal quantity, BillingUser user)
    {
        var error = CheckQuantity(quantity);
        if (error is not null) return BillingResult.Fail(error);

        var service = await _repository.GetServiceAsync(branchServiceId);

        if (service is null || !service.IsActive)
        {
            return BillingResult.Fail("Choose a service from the price list.");
        }

        return await ChangeItemsAsync(invoiceId, user, (invoice, items) =>
        {
            if (service.BranchId != invoice.BranchId)
            {
                return (null, "This service is not in the price list of the invoice's branch.");
            }

            return (new InvoiceItem
            {
                InvoiceId = invoice.InvoiceId,
                ItemType = InvoiceItemType.Service,
                Description = Cut($"{service.ServiceName} ({service.ServiceCode})", 500),
                Quantity = Math.Round(quantity, 2),
                UnitPrice = service.BasePrice
            }, null);
        });
    }

    public async Task<BillingResult> AddManualItemAsync(long invoiceId, string itemType, string description, decimal quantity,
                                                       decimal unitPrice, BillingUser user)
    {
        description = (description ?? "").Trim();

        if (!InvoiceItemType.Manual.Contains(itemType)) return BillingResult.Fail("Choose the item type.");
        if (description.Length == 0) return BillingResult.Fail("Write what the charge is for.");
        if (description.Length > 500) return BillingResult.Fail("Description can be at most 500 characters.");

        var error = CheckQuantity(quantity) ?? CheckPrice(unitPrice);
        if (error is not null) return BillingResult.Fail(error);

        return await ChangeItemsAsync(invoiceId, user, (invoice, items) => (new InvoiceItem
        {
            InvoiceId = invoice.InvoiceId,
            ItemType = itemType,
            Description = description,
            Quantity = Math.Round(quantity, 2),
            UnitPrice = BillingCalculator.Money(unitPrice)
        }, null));
    }

    public async Task<BillingResult> AddConsultationFeeAsync(long invoiceId, BillingUser user)
    {
        var appointment = (await _repository.GetDetailsAsync(invoiceId))?.Appointment;

        if (appointment is null)
        {
            return BillingResult.Fail("This invoice has no appointment.");
        }

        var fee = ConsultationFee(appointment);

        if (fee <= 0)
        {
            return BillingResult.Fail("The doctor has no consultation fee.");
        }

        return await ChangeItemsAsync(invoiceId, user, (inv, items) =>
            items.Any(i => i.ItemType == InvoiceItemType.Consultation)
                ? (null, "The consultation fee is already in this invoice.")
                : (ConsultationItem(inv.InvoiceId, appointment, fee), null));
    }

    public async Task<BillingResult> RemoveItemAsync(long invoiceId, long invoiceItemId, BillingUser user)
    {
        var taxPercent = await GetTaxPercentAsync();

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var (invoice, error) = await LockDraftAsync(invoiceId);
            if (invoice is null) return BillingResult.Fail(error!);

            var item = invoice.InvoiceItems.FirstOrDefault(i => i.InvoiceItemId == invoiceItemId);

            if (item is null)
            {
                return BillingResult.Fail("This item was already removed.");
            }

            invoice.InvoiceItems.Remove(item);
            _repository.Remove(item);

            var note = DropDiscount(invoice, user);
            BillingCalculator.Recalculate(invoice, invoice.InvoiceItems.ToList(), 0, taxPercent);
            await _repository.SaveAsync();

            return BillingResult.Ok(invoice, $"{item.Description} removed.{note}");
        }));
    }

    // ---------------- Discount (FR-46) ----------------

    public async Task<BillingResult> ApplyDiscountAsync(long invoiceId, string discountType, decimal value, string? reason, BillingUser user)
    {
        reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        var limit = await GetDiscountLimitAsync(user.Roles);
        var taxPercent = await GetTaxPercentAsync();

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var (invoice, error) = await LockDraftAsync(invoiceId);
            if (invoice is null) return BillingResult.Fail(error!);

            if (invoice.InvoiceItems.Count == 0)
            {
                return BillingResult.Fail("Add the items first, then the discount.");
            }

            var amount = BillingCalculator.DiscountAmount(discountType, value, invoice.Subtotal, out var inputError);

            if (amount is null)
            {
                return BillingResult.Fail(inputError!);
            }

            // 0 = take the discount off.
            if (amount == 0)
            {
                if (invoice.DiscountAmount == 0)
                {
                    return BillingResult.Fail("There is no discount to remove.");
                }

                var oldAmount = invoice.DiscountAmount;
                BillingCalculator.Recalculate(invoice, invoice.InvoiceItems.ToList(), 0, taxPercent);
                Audit(invoice, BillingAudit.DiscountRemoved, user, new { OldAmount = oldAmount, Reason = reason ?? "Removed by user" });
                await _repository.SaveAsync();

                return BillingResult.Ok(invoice, "Discount removed.");
            }

            var reasonError = CheckReason(reason, "the discount");
            if (reasonError is not null) return BillingResult.Fail(reasonError);

            var percent = BillingCalculator.Percent(amount.Value, invoice.Subtotal);

            if (percent <= limit)
            {
                var old = invoice.DiscountAmount;
                BillingCalculator.Recalculate(invoice, invoice.InvoiceItems.ToList(), amount.Value, taxPercent);

                Audit(invoice, BillingAudit.DiscountApplied, user, new
                {
                    Amount = invoice.DiscountAmount,
                    Percent = percent,
                    OldAmount = old,
                    Limit = limit,
                    Reason = reason
                });

                await _repository.SaveAsync();
                return BillingResult.Ok(invoice, $"Discount {invoice.DiscountAmount:0.00} ({percent:0.##}%) applied.");
            }

            // Above the limit: wait for a Branch Manager / Admin. Totals are not changed until approved.
            invoice.Status = InvoiceStatus.PendingApproval;

            Audit(invoice, BillingAudit.DiscountRequested, user, new DiscountRequest
            {
                Amount = amount.Value,
                Percent = percent,
                Reason = reason!,
                RequestedByUserId = user.UserId,
                RequestedByName = user.UserName,
                RequesterLimit = limit,
                RequestedAt = DateTime.Now
            });

            await _repository.SaveAsync();

            return BillingResult.Ok(invoice,
                $"Discount {amount:0.00} ({percent:0.##}%) is above your limit of {limit:0.##}%. " +
                "It was sent to a Branch Manager for approval. The invoice is locked until then.");
        }));
    }

    public async Task<BillingResult> ApproveDiscountAsync(long invoiceId, string? note, BillingUser user)
    {
        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();

        if (note is { Length: > BillingRules.MaxReasonLength })
        {
            return BillingResult.Fail($"Note can be at most {BillingRules.MaxReasonLength} characters.");
        }

        if (!user.IsApprover)
        {
            return BillingResult.Fail("Only a Branch Manager or Admin can approve a discount.");
        }

        var limit = await GetDiscountLimitAsync(user.Roles);
        var taxPercent = await GetTaxPercentAsync();

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var (invoice, request, error) = await LockPendingAsync(invoiceId);
            if (invoice is null) return BillingResult.Fail(error!);

            if (request!.RequestedByUserId == user.UserId)
            {
                return BillingResult.Fail("You asked for this discount, so another manager must approve it.");
            }

            if (request.Percent > limit)
            {
                return BillingResult.Fail($"This discount ({request.Percent:0.##}%) is above your own limit of {limit:0.##}%.");
            }

            BillingCalculator.Recalculate(invoice, invoice.InvoiceItems.ToList(), request.Amount, taxPercent);
            invoice.Status = InvoiceStatus.Draft;

            Audit(invoice, BillingAudit.DiscountApproved, user, new
            {
                Amount = invoice.DiscountAmount,
                request.Percent,
                request.Reason,
                RequestedBy = request.RequestedByName,
                Note = note
            });

            await _repository.SaveAsync();

            return BillingResult.Ok(invoice,
                $"Discount {invoice.DiscountAmount:0.00} ({request.Percent:0.##}%) approved. The desk can finalize the invoice now.");
        }));
    }

    public async Task<BillingResult> RejectDiscountAsync(long invoiceId, string? reason, BillingUser user)
    {
        reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var (invoice, request, error) = await LockPendingAsync(invoiceId);
            if (invoice is null) return BillingResult.Fail(error!);

            // The requester can withdraw their own request. Anyone else must be an approver and give a reason.
            var withdraw = request!.RequestedByUserId == user.UserId;

            if (!withdraw && !user.IsApprover)
            {
                return BillingResult.Fail("Only a Branch Manager or Admin can reject a discount.");
            }

            if (!withdraw)
            {
                var reasonError = CheckReason(reason, "rejecting");
                if (reasonError is not null) return BillingResult.Fail(reasonError);
            }

            invoice.Status = InvoiceStatus.Draft;

            Audit(invoice, BillingAudit.DiscountRejected, user, new
            {
                request.Amount,
                request.Percent,
                RequestedBy = request.RequestedByName,
                Withdrawn = withdraw,
                Reason = reason ?? "Withdrawn by the requester"
            });

            await _repository.SaveAsync();

            return BillingResult.Ok(invoice, withdraw
                ? "Discount request withdrawn. The invoice can be changed again."
                : "Discount rejected. The invoice is back to Draft without that discount.");
        }));
    }

    // ---------------- Finalize / Cancel ----------------

    public async Task<BillingResult> FinalizeAsync(long invoiceId, BillingUser user)
    {
        var taxPercent = await GetTaxPercentAsync();

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var (invoice, error) = await LockDraftAsync(invoiceId);
            if (invoice is null) return BillingResult.Fail(error!);

            if (invoice.InvoiceItems.Count == 0)
            {
                return BillingResult.Fail("Add at least one item before finalizing.");
            }

            // Last calculation with the final tax setting. The discount amount stays as given / approved.
            BillingCalculator.Recalculate(invoice, invoice.InvoiceItems.ToList(), invoice.DiscountAmount, taxPercent);

            var now = DateTime.Now;
            invoice.Status = invoice.TotalAmount <= 0 ? InvoiceStatus.Paid : InvoiceStatus.Unpaid;
            invoice.IssuedAt = now;
            invoice.FinalizedAt = now;
            invoice.DueDate = now.Date;

            Audit(invoice, BillingAudit.Finalized, user, new
            {
                invoice.InvoiceNo,
                invoice.Subtotal,
                invoice.DiscountAmount,
                invoice.TaxAmount,
                invoice.TotalAmount,
                Items = invoice.InvoiceItems.Count
            });

            await _repository.SaveAsync();

            return BillingResult.Ok(invoice,
                $"Invoice {invoice.InvoiceNo} finalized. Total {invoice.TotalAmount:0.00}. It is locked now and ready to print.");
        }));
    }

    public async Task<BillingResult> CancelAsync(long invoiceId, string? reason, BillingUser user)
    {
        reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

        var reasonError = CheckReason(reason, "cancelling");
        if (reasonError is not null) return BillingResult.Fail(reasonError);

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var invoice = await _repository.LockForUpdateAsync(invoiceId);

            if (invoice is null)
            {
                return BillingResult.Fail("Invoice not found.");
            }

            if (invoice.Status == InvoiceStatus.Cancelled)
            {
                return BillingResult.Fail("This invoice is already cancelled.");
            }

            if (InvoiceStatus.IsFinalized(invoice.Status))
            {
                if (!user.IsApprover)
                {
                    return BillingResult.Fail("A finalized invoice can be cancelled only by a Branch Manager or Admin.");
                }

                var balance = BillingCalculator.Balance(invoice);

                if (balance.Paid - balance.Refunded > 0)
                {
                    return BillingResult.Fail("Money was received for this invoice. Refund it first, then cancel.");
                }
            }

            // Task 18: an open insurance claim must be withdrawn / rejected first.
            var openClaim = invoice.InsuranceClaims.FirstOrDefault(c => ClaimStatus.IsOpen(c.Status));
            if (openClaim is not null)
            {
                return BillingResult.Fail($"Insurance claim {openClaim.ClaimNo} is open for this invoice. Withdraw or reject it first, then cancel.");
            }

            var oldStatus = invoice.Status;
            invoice.Status = InvoiceStatus.Cancelled;

            Audit(invoice, BillingAudit.Cancelled, user, new
            {
                invoice.InvoiceNo,
                OldStatus = oldStatus,
                invoice.TotalAmount,
                Reason = reason
            });

            await _repository.SaveAsync();

            return BillingResult.Ok(invoice,
                $"Invoice {invoice.InvoiceNo} cancelled (kept in history). You can make a new invoice for the visit if needed.");
        }));
    }

    // ---------------- Settings ----------------

    public async Task<decimal> GetDiscountLimitAsync(IEnumerable<string> roles)
    {
        var settings = await _repository.GetSettingsAsync(BillingRules.DiscountLimitKeyPrefix);
        decimal best = 0;

        foreach (var role in roles.Where(r => BillingRules.DiscountRoles.Contains(r)))
        {
            var limit = ReadPercent(settings, BillingRules.DiscountLimitKeyPrefix + role) ?? BillingRules.DefaultDiscountLimit(role);
            best = Math.Max(best, limit);
        }

        return best;
    }

    public async Task<decimal> GetTaxPercentAsync()
    {
        var settings = await _repository.GetSettingsAsync(BillingRules.TaxPercentKey);
        return ReadPercent(settings, BillingRules.TaxPercentKey) ?? BillingRules.DefaultTaxPercent;
    }

    // ---------------- Helpers ----------------

    // Shared code for "add an item": lock, check Draft, build the item, drop the discount, recalculate, save.
    private async Task<BillingResult> ChangeItemsAsync(long invoiceId, BillingUser user,
        Func<Invoice, List<InvoiceItem>, (InvoiceItem? Item, string? Error)> build)
    {
        var taxPercent = await GetTaxPercentAsync();

        return await SafeAsync(() => _repository.RunInTransactionAsync(async () =>
        {
            var (invoice, error) = await LockDraftAsync(invoiceId);
            if (invoice is null) return BillingResult.Fail(error!);

            if (invoice.InvoiceItems.Count >= BillingRules.MaxItems)
            {
                return BillingResult.Fail($"An invoice can have at most {BillingRules.MaxItems} items.");
            }

            var (item, buildError) = build(invoice, invoice.InvoiceItems.ToList());

            if (item is null)
            {
                return BillingResult.Fail(buildError!);
            }

            invoice.InvoiceItems.Add(item);
            _repository.Add(item);

            var note = DropDiscount(invoice, user);
            BillingCalculator.Recalculate(invoice, invoice.InvoiceItems.ToList(), 0, taxPercent);
            await _repository.SaveAsync();

            return BillingResult.Ok(invoice, $"{item.Description} added ({BillingCalculator.Gross(item):0.00}).{note}");
        }));
    }

    // Items changed: an old discount no longer fits the new subtotal, so it is taken off (and logged).
    private string DropDiscount(Invoice invoice, BillingUser user)
    {
        if (invoice.DiscountAmount == 0) return "";

        Audit(invoice, BillingAudit.DiscountRemoved, user, new
        {
            OldAmount = invoice.DiscountAmount,
            Reason = "Items changed"
        });

        return " The discount was removed because the items changed. Give it again if needed.";
    }

    private async Task<(Invoice? Invoice, string? Error)> LockDraftAsync(long invoiceId)
    {
        var invoice = await _repository.LockForUpdateAsync(invoiceId);

        if (invoice is null) return (null, "Invoice not found.");

        return invoice.Status switch
        {
            InvoiceStatus.Draft => (invoice, null),
            InvoiceStatus.PendingApproval => (null, "A discount is waiting for approval. The invoice cannot change until it is approved or rejected."),
            InvoiceStatus.Cancelled => (null, "This invoice is cancelled."),
            _ => (null, "This invoice is finalized and locked.")
        };
    }

    private async Task<(Invoice? Invoice, DiscountRequest? Request, string? Error)> LockPendingAsync(long invoiceId)
    {
        var invoice = await _repository.LockForUpdateAsync(invoiceId);

        if (invoice is null) return (null, null, "Invoice not found.");

        if (invoice.Status != InvoiceStatus.PendingApproval)
        {
            return (null, null, "This invoice has no discount waiting for approval (maybe someone else already answered it).");
        }

        var request = ReadRequest((await _repository.GetAuditsAsync(invoiceId))
            .FirstOrDefault(a => a.Action == BillingAudit.DiscountRequested));

        return request is null
            ? (null, null, "The discount request was not found.")
            : (invoice, request, null);
    }

    private static decimal ConsultationFee(Appointment appointment)
    {
        // Fee saved on the appointment at booking time; if it is 0, the doctor's current fee.
        var fee = appointment.ConsultationFee > 0
            ? appointment.ConsultationFee
            : appointment.ScheduleSlot?.DoctorBranchDepartment?.Doctor?.ConsultationFee ?? 0;

        return BillingCalculator.Money(fee);
    }

    private static InvoiceItem ConsultationItem(long invoiceId, Appointment appointment, decimal fee)
    {
        var link = appointment.ScheduleSlot?.DoctorBranchDepartment;
        var doctor = link?.Doctor?.FullName;
        var department = link?.BranchDepartment?.Department?.DepartmentName;

        var text = "Consultation fee";
        if (!string.IsNullOrWhiteSpace(doctor)) text += $" - {doctor}";
        if (!string.IsNullOrWhiteSpace(department)) text += $" ({department})";

        return new InvoiceItem
        {
            InvoiceId = invoiceId,
            ItemType = InvoiceItemType.Consultation,
            Description = Cut(text, 500),
            Quantity = 1,
            UnitPrice = fee
        };
    }

    // Append-only audit row. "By" = the user's name, so the history box can show who did it.
    private void Audit(Invoice invoice, string action, BillingUser user, object values)
    {
        var data = JsonSerializer.SerializeToNode(values)!.AsObject();
        data["By"] = user.UserName;

        _repository.Add(new AuditLog
        {
            UserId = user.UserId,
            Action = action,
            EntityName = nameof(Invoice),
            EntityId = invoice.InvoiceId.ToString(),
            NewValues = data.ToJsonString(),
            IPAddress = user.IpAddress is { Length: > 45 } ? user.IpAddress[..45] : user.IpAddress,
            CreatedAt = DateTime.Now
        });
    }

    private static InvoiceHistoryEntry History(AuditLog audit)
    {
        var json = audit.NewValues;
        var reason = ReadString(json, "Reason");
        var amount = ReadDecimal(json, "Amount");
        var percent = ReadDecimal(json, "Percent");
        var discount = amount is null ? "" : $"{amount:0.00}" + (percent is null ? "" : $" ({percent:0.##}%)");

        var (label, text) = audit.Action switch
        {
            BillingAudit.Created => ("Created", ""),
            BillingAudit.DiscountApplied => ("Discount applied", $"{discount} - {reason}"),
            BillingAudit.DiscountRequested => ("Discount requested", $"{discount} - {reason}"),
            BillingAudit.DiscountApproved => ("Discount approved", discount + Suffix(ReadString(json, "Note"))),
            BillingAudit.DiscountRejected => (ReadBool(json, "Withdrawn") ? "Discount request withdrawn" : "Discount rejected", $"{discount} - {reason}"),
            BillingAudit.DiscountRemoved => ("Discount removed", $"{ReadDecimal(json, "OldAmount"):0.00} - {reason}"),
            BillingAudit.Finalized => ("Finalized", $"Total {ReadDecimal(json, "TotalAmount"):0.00}"),
            BillingAudit.Cancelled => ("Cancelled", reason ?? ""),

            // Payment & Refund (Task 11)
            PaymentAudit.Received => ("Payment received", PaymentText(json)),
            PaymentAudit.OnlineStarted => ("Online payment started", PaymentText(json)),
            PaymentAudit.OnlineSucceeded => ("Online payment received", PaymentText(json)),
            PaymentAudit.OnlineFailed => ("Online payment failed", PaymentText(json)),
            PaymentAudit.OnlineCancelled => ("Online payment cancelled", PaymentText(json)),
            PaymentAudit.RefundRequested => ("Refund requested", PaymentText(json)),
            PaymentAudit.RefundCompleted => ("Refund completed", PaymentText(json)),
            PaymentAudit.RefundRejected => (ReadBool(json, "Withdrawn") ? "Refund request withdrawn" : "Refund rejected", PaymentText(json)),

            // Insurance & Claims (Task 18)
            _ when audit.Action.StartsWith("InsuranceClaim") => (InsuranceClaimFacade.History(audit).Action, InsuranceClaimFacade.History(audit).Text),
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

    // "500.00 - Cash - MR-000012 - ref 1234 - reason"
    private static string PaymentText(string? json)
    {
        var parts = new List<string?>
        {
            ReadDecimal(json, "Amount") is decimal a ? a.ToString("0.00") : null,
            ReadString(json, "Method") is string m ? PaymentMethod.Label(m) : null,
            ReadString(json, "ReceiptNo"),
            ReadString(json, "Reference") is string r ? "ref " + r : null,
            ReadString(json, "Reason"),
            ReadString(json, "Note")
        };

        return string.Join(" - ", parts.Where(x => !string.IsNullOrWhiteSpace(x)));
    }

    private static string Suffix(string? note) => string.IsNullOrWhiteSpace(note) ? "" : $" - {note}";

    private static DiscountRequest? ReadRequest(AuditLog? audit)
    {
        if (audit?.NewValues is null) return null;

        try
        {
            return JsonSerializer.Deserialize<DiscountRequest>(audit.NewValues);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? ReadString(string? json, string name)
        => ReadProperty(json, name, e => e.ValueKind == JsonValueKind.String ? e.GetString() : null);

    private static decimal? ReadDecimal(string? json, string name)
        => ReadProperty<decimal?>(json, name, e => e.ValueKind == JsonValueKind.Number ? e.GetDecimal() : null);

    private static bool ReadBool(string? json, string name)
        => ReadProperty<bool?>(json, name, e => e.ValueKind == JsonValueKind.True) ?? false;

    private static T? ReadProperty<T>(string? json, string name, Func<JsonElement, T?> read)
    {
        if (string.IsNullOrWhiteSpace(json)) return default;

        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty(name, out var value) ? read(value) : default;
        }
        catch (JsonException)
        {
            return default;
        }
    }

    private static decimal? ReadPercent(Dictionary<string, string?> settings, string key)
    {
        if (settings.TryGetValue(key, out var text) &&
            decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) &&
            value >= 0 && value <= 100)
        {
            return value;
        }

        return null;
    }

    private static string? CheckQuantity(decimal quantity)
    {
        if (quantity <= 0 || quantity > BillingRules.MaxQuantity)
        {
            return $"Quantity must be more than 0 and at most {BillingRules.MaxQuantity:0}.";
        }

        return null;
    }

    private static string? CheckPrice(decimal unitPrice)
    {
        if (unitPrice < 0 || unitPrice > BillingRules.MaxUnitPrice)
        {
            return $"Unit price must be 0 to {BillingRules.MaxUnitPrice:0}.";
        }

        return null;
    }

    private static string? CheckReason(string? reason, string forWhat)
    {
        if (reason is null || reason.Length < BillingRules.MinReasonLength || reason.Length > BillingRules.MaxReasonLength)
        {
            return $"Write a reason for {forWhat} ({BillingRules.MinReasonLength} to {BillingRules.MaxReasonLength} characters).";
        }

        return null;
    }

    private static string Cut(string text, int max) => text.Length > max ? text[..max] : text;

    private static async Task<BillingResult> SafeAsync(Func<Task<BillingResult>> action)
    {
        try
        {
            return await action();
        }
        catch (DbUpdateConcurrencyException)
        {
            return BillingResult.Fail("This invoice was changed by someone else at the same time. Please reload and try again.");
        }
        catch (DbUpdateException)
        {
            return BillingResult.Fail("Could not save. Please try again.");
        }
    }
}
