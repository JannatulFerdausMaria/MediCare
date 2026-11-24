
using Microsoft.AspNetCore.Identity;

namespace MediCare.Entities;

/// <summary>
/// Custom Identity user claim entity for MediCare.
/// Maps to the existing dbo.UserClaim table.
/// </summary>
public class UserClaim : IdentityUserClaim<string>
{
    // Navigation property
    public virtual ApplicationUser User { get; set; } = null!;
}
