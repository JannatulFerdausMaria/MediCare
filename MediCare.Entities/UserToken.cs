
using Microsoft.AspNetCore.Identity;

namespace MediCare.Entities;

/// <summary>
/// Custom Identity user token entity for MediCare.
/// Maps to the existing dbo.UserToken table.
/// </summary>
public class UserToken : IdentityUserToken<string>
{
    // Navigation property
    public virtual ApplicationUser User { get; set; } = null!;
}
