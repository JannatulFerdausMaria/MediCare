namespace MediCare.Framework
{
    /// <summary>
    /// Payment.PaymentMethod (max 30 characters).
    ///  Cash          - taken at the desk.
    ///  Card          - POS machine at the desk. The POS slip / approval number is saved as the reference.
    ///  MobileBanking - bKash / Nagad / Rocket to the hospital number. The transaction ID is saved as the reference.
    ///  Online        - patient pays through the payment gateway (sandbox here). Confirmed only by the webhook.
    ///  Insurance     - money from the insurance company for a claim (Task 18). Recorded only from the claim
    ///                  screen ("Record insurer payment"), never from the desk payment form, and never refunded here.
    /// </summary>
    public static class PaymentMethod
    {
        public const string Cash = "Cash";
        public const string Card = "Card";
        public const string MobileBanking = "MobileBanking";
        public const string Online = "Online";
        public const string Insurance = "Insurance";   // Task 18

        public static readonly string[] All = { Cash, Card, MobileBanking, Online, Insurance };

        // Methods the desk records by hand (money already received).
        public static readonly string[] Desk = { Cash, Card, MobileBanking };

        // These need a reference number (POS approval no. / mobile transaction ID).
        public static bool NeedsReference(string method) => method is Card or MobileBanking;

        public static string Label(string method) => method switch
        {
            MobileBanking => "Mobile banking",
            Online => "Online (gateway)",
            Insurance => "Insurance claim",
            _ => method
        };
    }

    /// <summary>
    /// Payment and refund rules (FR-47 to FR-50).
    /// </summary>
    public static class PaymentRules
    {
        public const string Currency = "BDT";

        // Money receipt number shown on screen / print: MR-000123 (from PaymentId, no new column needed).
        public const string ReceiptPrefix = "MR-";
        public static string ReceiptNo(long paymentId) => ReceiptPrefix + paymentId.ToString("D6");

        public const decimal MinAmount = 1m;          // smallest payment (unless the balance itself is smaller)
        public const int MaxReferenceLength = 100;

        // An online checkout that is not finished in this time is cancelled (link expired).
        public const int CheckoutExpiryMinutes = 30;

        public const int MinReasonLength = 5;
        public const int MaxReasonLength = 300;
    }

    /// <summary>
    /// The fake (sandbox) payment gateway that stands in for SSLCommerz / bKash / Stripe during development.
    /// No real money, no real credentials. Webhooks are signed with HMAC-SHA256 like a real gateway.
    /// </summary>
    public static class SandboxGateway
    {
        public const string ProviderName = "SandboxPay";       // Payment.GatewayName and WebhookEvent.ProviderName

        public const string SessionPrefix = "SBX-CS-";         // checkout session id, saved in Payment.GatewayTxnId
        public const string RefundPrefix = "SBX-RF-";          // gateway refund id, saved in Refund.GatewayRefundId

        public const string SignatureHeader = "X-Sandbox-Signature";

        // appsettings / User Secrets keys. Without them: enabled in Development only, with the dev secret below.
        public const string EnabledKey = "Payments:Sandbox:Enabled";
        public const string SecretKey = "Payments:Sandbox:WebhookSecret";
        public const string DevelopmentSecret = "medicare-sandbox-dev-secret";
    }

    /// <summary>
    /// Webhook event types sent by the sandbox gateway.
    /// </summary>
    public static class GatewayEventType
    {
        public const string PaymentSucceeded = "payment.succeeded";
        public const string PaymentFailed = "payment.failed";
    }

    /// <summary>
    /// WebhookEvent.ProcessingStatus (max 20 characters).
    /// The table has a UNIQUE index on (ProviderName, EventId): the same event can be saved only once,
    /// so a webhook sent again (retry, double click, replay) is never processed twice.
    /// </summary>
    public static class WebhookStatus
    {
        public const string Received = "Received";
        public const string Processed = "Processed";
        public const string Ignored = "Ignored";     // valid event, but nothing to change (payment already final)
        public const string Failed = "Failed";       // could not be applied (unknown payment, wrong amount)
    }

    /// <summary>
    /// AuditLog.Action values written by the payment module. Saved against the invoice
    /// (EntityName = "Invoice") so they show in the invoice History box.
    /// </summary>
    public static class PaymentAudit
    {
        public const string Received = "PaymentReceived";
        public const string OnlineStarted = "PaymentOnlineStarted";
        public const string OnlineSucceeded = "PaymentOnlineSucceeded";
        public const string OnlineFailed = "PaymentOnlineFailed";
        public const string OnlineCancelled = "PaymentOnlineCancelled";
        public const string RefundRequested = "RefundRequested";
        public const string RefundCompleted = "RefundCompleted";
        public const string RefundRejected = "RefundRejected";
    }
}
