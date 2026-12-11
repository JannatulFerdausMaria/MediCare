using MediCare.Entities;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Insurance money rules (FR-51), all on the server. The screens only show the result.
///   Coverage amount = invoice total x policy coverage %
///   Remaining limit = policy coverage limit - (claimed / approved / paid on the policy's other claims)
///   Max claim       = smallest of: coverage amount, remaining limit, what is still outstanding on the invoice
///   Held amount     = open claim: Submitted -> claimed amount, Approved / Partly approved -> approved amount.
///                     The patient pays only Outstanding - held. A Rejected / Cancelled claim holds nothing.
/// </summary>
public static class InsuranceCalculator
{
    // How much one claim holds (or used) on its policy limit.
    public static decimal UsedAmount(InsuranceClaim claim) => claim.Status switch
    {
        ClaimStatus.Submitted => claim.ClaimedAmount,
        ClaimStatus.Approved or ClaimStatus.PartiallyApproved or ClaimStatus.Paid => claim.ApprovedAmount,
        _ => 0m
    };

    // Amount held on an invoice by its open claims.
    public static decimal HeldAmount(IEnumerable<InsuranceClaim>? claims)
        => claims?.Where(c => ClaimStatus.IsOpen(c.Status)).Sum(UsedAmount) ?? 0m;

    public static decimal UsedOnPolicy(InsurancePolicy policy, long? exceptClaimId = null)
        => policy.InsuranceClaims.Where(c => c.InsuranceClaimId != exceptClaimId).Sum(UsedAmount);

    public static PolicyView ToView(InsurancePolicy policy, DateTime today)
    {
        var used = UsedOnPolicy(policy);

        return new PolicyView
        {
            Policy = policy,
            CoveragePercent = InsuranceRules.ReadCoveragePercent(policy.CoverageDetails),
            Notes = InsuranceRules.ReadNotes(policy.CoverageDetails),
            DisplayStatus = PolicyStatus.Display(policy.Status, policy.ValidFrom, policy.ValidTo, today),
            Used = used,
            Remaining = policy.CoverageLimit.HasValue ? Math.Max(0, policy.CoverageLimit.Value - used) : null
        };
    }

    // Why a policy cannot be used for this invoice (null = it can).
    // serviceDate = the day of the visit / invoice. The policy must cover that day.
    public static string? CannotUse(InsurancePolicy policy, Invoice invoice, DateTime serviceDate)
    {
        if (policy.PatientId != invoice.PatientId) return "This policy belongs to another patient.";
        if (policy.Status != PolicyStatus.Active) return "Policy is inactive.";

        var day = serviceDate.Date;
        if (day < policy.ValidFrom.Date) return $"Policy starts on {policy.ValidFrom:dd MMM yyyy}, after the visit date ({day:dd MMM yyyy}).";
        if (day > policy.ValidTo.Date) return $"Policy ended on {policy.ValidTo:dd MMM yyyy}, before the visit date ({day:dd MMM yyyy}).";

        var percent = InsuranceRules.ReadCoveragePercent(policy.CoverageDetails);
        if (percent is null or <= 0) return "Policy has no coverage percent. Edit the policy first.";

        return null;
    }

    // The visit day used for the validity check: appointment day if known, else the day the invoice was made.
    public static DateTime ServiceDate(Invoice invoice) => invoice.IssuedAt.Date;

    public static ClaimOption Option(InsurancePolicy policy, Invoice invoice, InvoiceBalance balance, DateTime today)
    {
        var view = ToView(policy, today);
        var percent = view.CoveragePercent ?? 0;
        var coverage = BillingCalculator.Money(invoice.TotalAmount * percent / 100);

        // What is left to pay on the invoice, not counting the hold of the claim we are replacing (none here).
        var payable = balance.PatientDue;

        var max = Math.Min(coverage, payable);
        var parts = new List<string> { $"{percent:0.##}% of total {invoice.TotalAmount:0.00} = {coverage:0.00}" };

        if (view.Remaining.HasValue)
        {
            parts.Add($"limit left {view.Remaining.Value:0.00}");
            max = Math.Min(max, view.Remaining.Value);
        }

        if (payable < coverage) parts.Add($"still to pay on the invoice {payable:0.00}");

        return new ClaimOption
        {
            Policy = view,
            CoverageAmount = coverage,
            MaxClaim = Math.Max(0, BillingCalculator.Money(max)),
            Explanation = string.Join(", ", parts)
        };
    }
}
