using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.BranchHoliday in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class BranchHoliday
{
    [Key]
    public int BranchHolidayId { get; set; }
    public int BranchId { get; set; }
    [Required]
    [StringLength(150)]
    public string HolidayName { get; set; } = string.Empty;
    public DateTime HolidayDate { get; set; }
    [StringLength(250)]
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(BranchId))]
    public virtual Branch Branch { get; set; } = null!;
}
