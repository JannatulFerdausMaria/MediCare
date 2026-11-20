using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.SystemSetting in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class SystemSetting
{
    [Key]
    public int SystemSettingId { get; set; }
    [Required]
    [StringLength(150)]
    public string SettingKey { get; set; } = string.Empty;
    public string? SettingValue { get; set; }
    [Required]
    [StringLength(30)]
    public string DataType { get; set; } = string.Empty;
    [Required]
    [StringLength(100)]
    public string Category { get; set; } = string.Empty;
    [StringLength(500)]
    public string? Description { get; set; }
    public bool IsEncrypted { get; set; }
    public bool IsActive { get; set; }
    [StringLength(450)]
    public string? UpdatedByUserId { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(UpdatedByUserId))]
    public virtual ApplicationUser? UpdatedByUser { get; set; }
}
