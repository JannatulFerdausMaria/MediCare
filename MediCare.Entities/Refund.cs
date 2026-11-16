namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Refund in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Refund
{
    public long RefundId { get; set; }
    public long PaymentId { get; set; }
    public decimal RefundAmount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string RequestedByUserId { get; set; } = string.Empty;
    public string? ApprovedByUserId { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? GatewayRefundId { get; set; }
}
