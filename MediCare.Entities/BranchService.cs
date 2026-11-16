namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.BranchService in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class BranchService
{
    public int BranchServiceId { get; set; }
    public int BranchId { get; set; }
    public string ServiceCode { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal BasePrice { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
