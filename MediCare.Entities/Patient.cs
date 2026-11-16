namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Patient in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Patient
{
    public int PatientId { get; set; }
    public string PatientNo { get; set; } = string.Empty;
    public string? UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? BloodGroup { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? GuardianName { get; set; }
    public string? GuardianPhone { get; set; }
    public string? EmergencyContact { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
