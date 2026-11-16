namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Referral in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Referral
{
    public long ReferralId { get; set; }
    public string ReferralNo { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public int FromDoctorId { get; set; }
    public int? ToDoctorId { get; set; }
    public int? FromDoctorBranchDepartmentId { get; set; }
    public int? ToDoctorBranchDepartmentId { get; set; }
    public long? ConsultationId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? ClinicalSummary { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? AccessExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
