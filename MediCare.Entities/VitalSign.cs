namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.VitalSign in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class VitalSign
{
    public long VitalSignId { get; set; }
    public long ConsultationId { get; set; }
    public string? BloodPressure { get; set; }
    public decimal? Pulse { get; set; }
    public decimal? Temperature { get; set; }
    public decimal? SpO2 { get; set; }
    public decimal? Weight { get; set; }
    public decimal? Height { get; set; }
    public string RecordedByUserId { get; set; } = string.Empty;
    public DateTime RecordedAt { get; set; }
}
