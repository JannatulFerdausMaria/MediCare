namespace MediCare.Framework
{
    /// <summary>
    /// Invoice status (Invoice.Status, max 20 characters).
    ///  Draft           - being prepared, items can change.
    ///  PendingApproval - a discount above the user's limit is waiting for a Branch Manager / Admin. Locked.
    ///  Unpaid / PartiallyPaid / Paid - finalized (locked). Payment module (Task 11) moves between these.
    ///  Cancelled       - kept forever with the reason in AuditLog (no hard delete).
    /// </summary>
    public static class InvoiceStatus
    {
        public const string Draft = "Draft";
        public const string PendingApproval = "PendingApproval";
        public const string Unpaid = "Unpaid";
        public const string PartiallyPaid = "PartiallyPaid";
        public const string Paid = "Paid";
        public const string Cancelled = "Cancelled";

        public static readonly string[] All = { Draft, PendingApproval, Unpaid, PartiallyPaid, Paid, Cancelled };

        // Finalized = locked, has a final total, can be paid.
        public static readonly string[] Finalized = { Unpaid, PartiallyPaid, Paid };

        public static bool IsFinalized(string status) => Finalized.Contains(status);

        public static string Label(string status) => status switch
        {
            PendingApproval => "Waiting for discount approval",
            PartiallyPaid => "Partially paid",
            _ => status
        };
    }

    /// <summary>
    /// InvoiceItem.ItemType (max 50 characters).
    /// </summary>
    public static class InvoiceItemType
    {
        public const string Consultation = "Consultation";   // doctor fee, price from the appointment
        public const string Service = "Service";             // from the branch price list (BranchService)
        public const string Medicine = "Medicine";
        public const string Test = "Test";
        public const string Procedure = "Procedure";
        public const string Other = "Other";

        public static readonly string[] All = { Consultation, Service, Medicine, Test, Procedure, Other };

        // Types the desk can type by hand (description + price).
        public static readonly string[] Manual = { Medicine, Test, Procedure, Other };

        // Doctor consultation is VAT exempt. Everything else gets the configured tax.
        public static bool IsTaxable(string itemType) => itemType != Consultation;
    }

    /// <summary>
    /// How the discount was typed on the screen.
    /// </summary>
    public static class DiscountType
    {
        public const string Percent = "Percent";
        public const string Amount = "Amount";
    }

    /// <summary>
    /// Billing rules (BR-18). Values marked "setting" can be changed without code:
    /// add a row in the SystemSetting table with that SettingKey (IsActive = 1).
    /// </summary>
    public static class BillingRules
    {
        public const string NumberPrefix = "INV-";            // INV-20261206-000001

        // Setting: tax (VAT) percent on taxable items. Default below when no setting row.
        public const string TaxPercentKey = "Billing.TaxPercent";
        public const decimal DefaultTaxPercent = 5m;

        // Setting: biggest discount (percent of the subtotal) a role can give without approval.
        // Key = DiscountLimitKeyPrefix + role name, e.g. "Billing.DiscountLimit.Receptionist".
        public const string DiscountLimitKeyPrefix = "Billing.DiscountLimit.";

        public static decimal DefaultDiscountLimit(string role) => role switch
        {
            AppRoles.SystemAdministrator => 100m,
            AppRoles.BranchManager => 100m,
            AppRoles.Receptionist => 5m,
            AppRoles.Accountant => 10m,   // Task 19
            _ => 0m
        };

        // Roles checked (in this order) to find a user's discount limit. The highest one wins.
        public static readonly string[] DiscountRoles =
        {
            AppRoles.SystemAdministrator, AppRoles.BranchManager, AppRoles.Receptionist, AppRoles.Accountant
        };

        public const int MaxItems = 50;
        public const decimal MaxQuantity = 1000m;
        public const decimal MaxUnitPrice = 1_000_000m;

        public const int MinReasonLength = 5;
        public const int MaxReasonLength = 300;

        // Invoices can be made for appointments in these states (not Cancelled / Expired / NoShow).
        public static readonly string[] BillableAppointmentStatus =
        {
            AppointmentStatus.Pending, AppointmentStatus.Confirmed, AppointmentStatus.Completed
        };
    }

    /// <summary>
    /// Payment.Status (max 20 characters). Only Successful payments count for the balance (BR-19):
    /// Outstanding = Total - successful payments + completed refunds.
    ///  Pending    - online checkout started, waiting for the gateway (webhook).
    ///  Successful - money received (cash / card / mobile at the desk, or online confirmed by the webhook).
    ///  Failed     - the gateway said the payment failed.
    ///  Cancelled  - the patient left the checkout, or the checkout link expired.
    /// </summary>
    public static class PaymentStatus
    {
        public const string Pending = "Pending";
        public const string Successful = "Successful";
        public const string Failed = "Failed";
        public const string Cancelled = "Cancelled";

        public static readonly string[] All = { Pending, Successful, Failed, Cancelled };
    }

    /// <summary>
    /// Refund.Status (max 20 characters).
    ///  Requested - asked by the desk, waiting for a Branch Manager / Admin. The amount is held (cannot be asked twice).
    ///  Completed - approved and the money was given back (cash) or sent back through the gateway (online).
    ///  Rejected  - rejected by an approver, or withdrawn by the person who asked.
    /// </summary>
    public static class RefundStatus
    {
        public const string Requested = "Requested";
        public const string Completed = "Completed";
        public const string Rejected = "Rejected";

        public static readonly string[] All = { Requested, Completed, Rejected };
    }

    /// <summary>
    /// AuditLog.Action values written by the billing module.
    /// </summary>
    public static class BillingAudit
    {
        public const string Created = "InvoiceCreated";
        public const string DiscountApplied = "InvoiceDiscountApplied";
        public const string DiscountRequested = "InvoiceDiscountRequested";
        public const string DiscountApproved = "InvoiceDiscountApproved";
        public const string DiscountRejected = "InvoiceDiscountRejected";
        public const string DiscountRemoved = "InvoiceDiscountRemoved";
        public const string Finalized = "InvoiceFinalized";
        public const string Cancelled = "InvoiceCancelled";
    }
}
