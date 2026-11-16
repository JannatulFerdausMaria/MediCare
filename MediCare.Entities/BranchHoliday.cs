namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.BranchHoliday in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class BranchHoliday
{
    public int BranchHolidayId { get; set; }
    public int BranchId { get; set; }
    public string HolidayName { get; set; } = string.Empty;
    public DateTime HolidayDate { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
