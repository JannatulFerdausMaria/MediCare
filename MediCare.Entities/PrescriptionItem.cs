namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.PrescriptionItem in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class PrescriptionItem
{
    public long PrescriptionItemId { get; set; }
    public long PrescriptionId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public string? Strength { get; set; }
    public string Dose { get; set; } = string.Empty;
    public string Frequency { get; set; } = string.Empty;
    public int DurationDays { get; set; }
    public decimal Quantity { get; set; }
    public decimal DispensedQuantity { get; set; }
    public string? Instructions { get; set; }
}
