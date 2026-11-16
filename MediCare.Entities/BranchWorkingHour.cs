namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.BranchWorkingHour in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class BranchWorkingHour
{
    public int BranchWorkingHourId { get; set; }
    public int BranchId { get; set; }
    public byte DayOfWeek { get; set; }
    public TimeSpan OpeningTime { get; set; }
    public TimeSpan ClosingTime { get; set; }
    public bool IsClosed { get; set; }
}
