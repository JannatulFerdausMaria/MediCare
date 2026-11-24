
using Microsoft.AspNetCore.Identity;

namespace MediCare.Entities;

/// <summary>
/// Custom Identity user login entity for MediCare.
/// Maps to the existing dbo.UserLogin table.
/// </summary>
public class UserLogin : IdentityUserLogin<string>
{
    // Navigation property
    public virtual ApplicationUser User { get; set; } = null!;
}
