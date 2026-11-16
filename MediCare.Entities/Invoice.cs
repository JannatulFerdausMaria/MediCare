namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Invoice in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Invoice
{
    public long InvoiceId { get; set; }
    public string InvoiceNo { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public int BranchId { get; set; }
    public long? AppointmentId { get; set; }
    public long? ConsultationId { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? FinalizedAt { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
