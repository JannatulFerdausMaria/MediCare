using System.Globalization;
using System.Text.RegularExpressions;

namespace MediCare.Framework
{
    /// <summary>
    /// InsurancePolicy.Status (max 20 characters).
    ///  Active   - can be used for new claims (while today is inside ValidFrom .. ValidTo).
    ///  Inactive - switched off by the desk (wrong policy, patient left the scheme). Old claims stay.
    /// "Expired" is not saved: it is shown when ValidTo has passed.
    /// </summary>
    public static class PolicyStatus
    {
        public const string Active = "Active";
        public const string Inactive = "Inactive";
        public const string Expired = "Expired";   // display only

        public static readonly string[] All = { Active, Inactive };

        // What the screen shows for a policy on a given day.
        public static string Display(string status, DateTime validFrom, DateTime validTo, DateTime today)
        {
            if (status != Active) return status;
            if (validTo.Date < today.Date) return Expired;
            if (validFrom.Date > today.Date) return "Not started";
            return Active;
        }

        public static string Badge(string display) => display switch
        {
            Active => "bg-success",
            Expired => "bg-secondary",
            Inactive => "bg-dark",
            _ => "bg-info text-dark"
        };
    }

    /// <summary>
    /// InsuranceClaim.Status (max 25 characters). FR-51 claim status tracking:
    ///  Submitted         - claim sent to the insurance company. The claimed amount is held on the invoice.
    ///  Approved          - insurer approved the full claimed amount.
    ///  PartiallyApproved - insurer approved less than claimed. The rest goes back to the patient.
    ///  Rejected          - insurer said no. Nothing is held; the patient pays the full balance.
    ///  Paid              - insurer's money received and set against the invoice balance (a Payment row, method Insurance).
    ///  Cancelled         - withdrawn by the hospital before the insurer answered (wrong policy / amount).
    /// </summary>
    public static class ClaimStatus
    {
        public const string Draft = "Draft";   // database default, not used by the screens
        public const string Submitted = "Submitted";
        public const string Approved = "Approved";
        public const string PartiallyApproved = "PartiallyApproved";
        public const string Rejected = "Rejected";
        public const string Paid = "Paid";
        public const string Cancelled = "Cancelled";

        public static readonly string[] All = { Submitted, Approved, PartiallyApproved, Rejected, Paid, Cancelled };

        // Open = still waiting for the insurer's answer or money. Its amount is held on the invoice.
        public static readonly string[] Open = { Submitted, Approved, PartiallyApproved };

        public static bool IsOpen(string status) => Open.Contains(status);

        // Approved (fully or partly) = waiting for the insurer's money.
        public static bool IsApproved(string status) => status is Approved or PartiallyApproved;

        public static string Label(string status) => status switch
        {
            PartiallyApproved => "Partially approved",
            _ => status
        };

        // Short text for the patient.
        public static string PatientText(string status) => status switch
        {
            Submitted => "Sent to insurer - waiting",
            Approved => "Approved - waiting for insurer payment",
            PartiallyApproved => "Partly approved - waiting for insurer payment",
            Rejected => "Rejected by insurer",
            Paid => "Paid by insurer",
            Cancelled => "Withdrawn",
            _ => status
        };

        public static string Badge(string status) => status switch
        {
            Submitted => "bg-info text-dark",
            Approved => "bg-primary",
            PartiallyApproved => "bg-warning text-dark",
            Rejected => "bg-danger",
            Paid => "bg-success",
            Cancelled => "bg-secondary",
            _ => "bg-light text-dark"
        };
    }

    /// <summary>
    /// Insurance &amp; claims rules (FR-51). Values marked "setting" are in System Settings → Insurance (Task 15).
    /// </summary>
    public static class InsuranceRules
    {
        public const string ClaimPrefix = "CLM-";     // CLM-20261208-000001

        public const decimal MinCoveragePercent = 1m;
        public const decimal MaxCoveragePercent = 100m;
        public const decimal DefaultCoveragePercent = 80m;   // setting Insurance.DefaultCoveragePercent

        public const int DefaultClaimWindowDays = 90;        // setting Insurance.ClaimWindowDays
        public const int MaxClaimWindowDays = 365;

        public const int MaxProviderLength = 150;
        public const int MaxPolicyNoLength = 100;
        public const int MaxNotesLength = 900;               // CoverageDetails is 1000; the coverage tag uses the rest
        public const decimal MaxCoverageLimit = 100_000_000m;

        public const int MinReasonLength = 5;
        public const int MaxReasonLength = 300;
        public const int MaxReferenceLength = 100;

        public const int MaxValidYears = 10;                 // ValidTo can be at most this many years after ValidFrom

        // ---- Coverage percent ----
        // The InsurancePolicy table has no "coverage percent" column. To avoid a migration it is kept at the
        // start of CoverageDetails as "[Coverage 80%]", followed by the desk's notes. Only these two helpers
        // read / write that text, so the screens always show a separate "Coverage %" box and a "Notes" box.
        private static readonly Regex CoverageTag = new(@"^\[Coverage\s+(?<p>\d{1,3}(\.\d{1,2})?)%\]\s*", RegexOptions.Compiled);

        public static string WriteCoverage(decimal percent, string? notes)
        {
            var tag = "[Coverage " + percent.ToString("0.##", CultureInfo.InvariantCulture) + "%]";
            notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
            return notes is null ? tag : tag + " " + notes;
        }

        // Percent saved in CoverageDetails, or null when it has none (old rows).
        public static decimal? ReadCoveragePercent(string? coverageDetails)
        {
            if (string.IsNullOrWhiteSpace(coverageDetails)) return null;

            var m = CoverageTag.Match(coverageDetails);
            return m.Success && decimal.TryParse(m.Groups["p"].Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var p)
                ? p
                : null;
        }

        // The notes part of CoverageDetails (without the tag).
        public static string? ReadNotes(string? coverageDetails)
        {
            if (string.IsNullOrWhiteSpace(coverageDetails)) return null;

            var notes = CoverageTag.Replace(coverageDetails, "").Trim();
            return notes.Length == 0 ? null : notes;
        }
    }

    /// <summary>
    /// AuditLog.Action values written by the insurance module. Claim steps are saved against the invoice
    /// (EntityName = "Invoice") so they show in the invoice History box. Policies are audited automatically
    /// (InsurancePolicyCreated / Updated / StatusChanged) by the audit interceptor (Task 14).
    /// </summary>
    public static class InsuranceAudit
    {
        public const string ClaimSubmitted = "InsuranceClaimSubmitted";
        public const string ClaimApproved = "InsuranceClaimApproved";
        public const string ClaimPartiallyApproved = "InsuranceClaimPartiallyApproved";
        public const string ClaimRejected = "InsuranceClaimRejected";
        public const string ClaimPaid = "InsuranceClaimPaid";
        public const string ClaimCancelled = "InsuranceClaimCancelled";
        public const string ClaimsExported = "InsuranceClaimsExported";
    }
}
