namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.UserBranch in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class UserBranch
{
    public string UserId { get; set; } = string.Empty;
    public int BranchId { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsActive { get; set; }
    public DateTime AssignedAt { get; set; }
    public string? AssignedByUserId { get; set; }
    public int UserBranchId { get; set; }
}
