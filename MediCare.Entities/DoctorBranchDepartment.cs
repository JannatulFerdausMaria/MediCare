
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.DoctorBranchDepartment in MediCareDB.
/// Represents a doctor's assignment to a branch and department.
/// </summary>
public class DoctorBranchDepartment
{
    [Key]
    public int DoctorBranchDepartmentId { get; set; }

    public int DoctorId { get; set; }

    public int BranchDepartmentId { get; set; }

    public bool IsPrimary { get; set; }

    public bool IsActive { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    [StringLength(450)]
    public string? AssignedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    // Navigation property for the assigning user.
    [ForeignKey(nameof(AssignedByUserId))]
    public virtual ApplicationUser? AssignedByUser { get; set; }

    // Navigation property for the branch and department assignment.
    [ForeignKey(nameof(BranchDepartmentId))]
    public virtual BranchDepartment? BranchDepartment { get; set; }

    // Navigation property for the doctor.
    [ForeignKey(nameof(DoctorId))]
    public virtual Doctor? Doctor { get; set; }

    public virtual ICollection<AppointmentWaitlist> AppointmentWaitlists
    { get; set; } = new List<AppointmentWaitlist>();

    public virtual ICollection<DoctorSchedule> DoctorSchedules
    { get; set; } = new List<DoctorSchedule>();

    public virtual ICollection<QueueToken> QueueTokens
    { get; set; } = new List<QueueToken>();

    public virtual ICollection<Referral> FromReferrals
    { get; set; } = new List<Referral>();

    public virtual ICollection<Referral> ToReferrals
    { get; set; } = new List<Referral>();

    public virtual ICollection<ScheduleException> ScheduleExceptions
    { get; set; } = new List<ScheduleException>();

    public virtual ICollection<ScheduleSlot> ScheduleSlots
    { get; set; } = new List<ScheduleSlot>();
}
