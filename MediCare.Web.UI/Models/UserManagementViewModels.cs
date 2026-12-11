using System.ComponentModel.DataAnnotations;
using MediCare.Facade.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.UI.Models;

/// <summary>
/// Super Admin creates a staff account (Task 19). Patients register themselves on the public site.
/// </summary>
public class StaffCreateViewModel
{
    [Required, StringLength(150)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Phone, StringLength(20)]
    [Display(Name = "Phone")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Select a role.")]
    public string Role { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), StringLength(100, MinimumLength = 8)]
    [Display(Name = "Temporary password")]
    public string Password { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    // Doctor role only: the doctor profile this login belongs to.
    [Display(Name = "Doctor profile")]
    public int? DoctorId { get; set; }

    // Branch Manager / Receptionist: required. Other staff: optional.
    public List<int> BranchIds { get; set; } = new();

    [ValidateNever] public List<SelectListItem> RoleOptions { get; set; } = new();
    [ValidateNever] public List<SelectListItem> DoctorOptions { get; set; } = new();
    [ValidateNever] public List<SelectListItem> BranchOptions { get; set; } = new();
}

/// <summary>
/// The edit screen: details, role & access, password, status.
/// </summary>
public class UserEditViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public bool IsActive { get; set; }
    public bool IsLockedOut { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsSelf { get; set; }

    public List<string> CurrentRoles { get; set; } = new();
    public UserLinks Links { get; set; } = new();

    public UserAccessInput Access { get; set; } = new();

    public List<SelectListItem> RoleOptions { get; set; } = new();
    public List<SelectListItem> DoctorOptions { get; set; } = new();
    public List<SelectListItem> BranchOptions { get; set; } = new();
}

public class UserDetailsInput
{
    [Required, StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Phone, StringLength(20)]
    public string? PhoneNumber { get; set; }
}

public class UserAccessInput
{
    [Required(ErrorMessage = "Select a role.")]
    public string Role { get; set; } = string.Empty;

    public int? DoctorId { get; set; }

    public List<int> BranchIds { get; set; } = new();
}

public class UserPasswordInput
{
    [Required, DataType(DataType.Password), StringLength(100, MinimumLength = 8)]
    public string NewPassword { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "The passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

/// <summary>
/// One number box on a role dashboard.
/// </summary>
public class StatCardViewModel
{
    public string Title { get; set; } = string.Empty;
    public string Value { get; set; } = "0";
    public string? Note { get; set; }
    public string Icon { get; set; } = "bi-circle";
    public string Color { get; set; } = "primary";
    public string? Url { get; set; }
}
