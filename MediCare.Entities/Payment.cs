namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Payment in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Payment
{
    public long PaymentId { get; set; }
    public long InvoiceId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
    public string? GatewayName { get; set; }
    public string? GatewayTxnId { get; set; }
    public string? IdempotencyKey { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? PaidAt { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
