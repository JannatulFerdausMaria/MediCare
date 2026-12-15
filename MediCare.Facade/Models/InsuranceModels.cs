using MediCare.Entities;
using MediCare.Framework;

namespace MediCare.Facade.Models;

/// <summary>
/// Result of an insurance action. Success = false means nothing was saved and Error says why.
/// </summary>
public class InsuranceResult
{
    public bool Success { get; private set; }
    public string? Error { get; private set; }
    public string? Message { get; private set; }
    public long Id { get; private set; }          // policy id or claim id
    public long InvoiceId { get; private set; }

    public static InsuranceResult Ok(long id, string message, long invoiceId = 0)
        => new() { Success = true, Id = id, Message = message, InvoiceId = invoiceId };

    public static InsuranceResult Fail(string error, long id = 0, long invoiceId = 0)
        => new() { Success = false, Error = error, Id = id, InvoiceId = invoiceId };
}

/// <summary>
/// Who is working on claims, and which branches they may see.
///  System Administrator / Receptionist - all branches (same as the invoice screens).
///  Branch Manager (not Admin)          - only claims of invoices of their branches (UserBranch).
/// Task 22 (FR-03): the web screens now set the scope from the user's BranchScope
/// (Receptionist / Accountant with branches are limited to their branches too).
/// </summary>
public class InsuranceViewer
{
    public BillingUser User { get; set; } = new();
    public bool IsAdmin { get; set; }
    public bool IsBranchManager { get; set; }
    public bool IsReceptionist { get; set; }
    public List<int> BranchIds { get; set; } = new();

    // Set by GetViewerAsync (old rule) and again by the web layer from the user's BranchScope (Task 22).
    public bool IsBranchScoped { get; set; }

    // null = all branches.
    public IReadOnlyCollection<int>? Branches => IsBranchScoped ? BranchIds : null;

    public bool CanSee(int branchId) => !IsBranchScoped || BranchIds.Contains(branchId);
}

/// <summary>
/// Add / edit policy form values (checked again on the server).
/// </summary>
public class PolicyInput
{
    public long? InsurancePolicyId { get; set; }
    public int PatientId { get; set; }
    public string? ProviderName { get; set; }
    public string? PolicyNumber { get; set; }
    public decimal CoveragePercent { get; set; }
    public decimal? CoverageLimit { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    public string? Notes { get; set; }
}

/// <summary>
/// One policy as the screens show it (coverage percent read from CoverageDetails, money used so far).
/// </summary>
public class PolicyView
{
    public InsurancePolicy Policy { get; set; } = null!;
    public decimal? CoveragePercent { get; set; }
    public string? Notes { get; set; }
    public string DisplayStatus { get; set; } = string.Empty;

    // Claimed / approved / paid on this policy (open + paid claims). null limit = no limit.
    public decimal Used { get; set; }
    public decimal? Remaining { get; set; }
}

/// <summary>
/// The insurance box on the staff invoice screen.
/// </summary>
public class InvoiceInsuranceInfo
{
    public List<InsuranceClaim> Claims { get; set; } = new();
    public InsuranceClaim? OpenClaim { get; set; }

    // Policies of the patient that can be used for this invoice now, with the most that can be claimed.
    public List<ClaimOption> Options { get; set; } = new();

    // Policies that exist but cannot be used (expired, inactive, not valid on the invoice date ...), with the reason.
    public List<(PolicyView Policy, string Reason)> NotUsable { get; set; } = new();

    // Why no claim can be made at all (draft invoice, already paid, time limit ...). null = can claim.
    public string? CannotClaimReason { get; set; }

    public int ClaimWindowDays { get; set; }
}

/// <summary>
/// One policy that can be used for a claim on an invoice, and the amount the server will allow.
///  Coverage amount = invoice total x coverage %
///  Max claim       = smallest of: coverage amount, remaining coverage limit, what the patient still owes.
/// </summary>
public class ClaimOption
{
    public PolicyView Policy { get; set; } = null!;
    public decimal CoverageAmount { get; set; }
    public decimal MaxClaim { get; set; }
    public string Explanation { get; set; } = string.Empty;
}

/// <summary>
/// One claim with its invoice money (claim details screen).
/// </summary>
public class ClaimDetails
{
    public InsuranceClaim Claim { get; set; } = null!;
    public InvoiceBalance Balance { get; set; } = new();
    public decimal? CoveragePercent { get; set; }
    public List<InvoiceHistoryEntry> History { get; set; } = new();

    // Insurer payments recorded for this claim (Payment rows, method Insurance).
    public List<Payment> Settlements { get; set; } = new();

    public Invoice Invoice => Claim.Invoice;
    public InsurancePolicy Policy => Claim.InsurancePolicy;
    public bool IsOpen => ClaimStatus.IsOpen(Claim.Status);

    // Amount the insurer is expected to pay now.
    public decimal ExpectedAmount => ClaimStatus.IsApproved(Claim.Status) ? Claim.ApprovedAmount : Claim.ClaimedAmount;
}

/// <summary>
/// Claims list with totals by status and by provider (Task 13 style summary + CSV / PDF export).
/// </summary>
public class ClaimSummary
{
    public List<InsuranceClaim> Claims { get; set; } = new();
    public List<ClaimSummaryRow> ByStatus { get; set; } = new();
    public List<ClaimSummaryRow> ByProvider { get; set; } = new();
    public decimal TotalClaimed { get; set; }
    public decimal TotalApproved { get; set; }
    public decimal TotalPaid { get; set; }
    public bool Truncated { get; set; }
}

public class ClaimSummaryRow
{
    public string Name { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Claimed { get; set; }
    public decimal Approved { get; set; }
    public decimal Paid { get; set; }
}
