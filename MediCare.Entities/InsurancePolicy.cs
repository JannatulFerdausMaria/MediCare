namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.InsurancePolicy in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class InsurancePolicy
{
    public long InsurancePolicyId { get; set; }
    public int PatientId { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public string PolicyNumber { get; set; } = string.Empty;
    public string? CoverageDetails { get; set; }
    public decimal? CoverageLimit { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
