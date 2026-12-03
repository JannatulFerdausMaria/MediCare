namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Settings for the FIRST System Administrator account (bootstrap admin).
///
/// The account is created only when the database has no System Administrator yet.
/// After that these values are not needed and are ignored.
///
/// Development: store them in User Secrets (never in source code).
/// Production:  store them in environment variables, e.g.
///              AdminSeed__Email and AdminSeed__Password.
/// </summary>
public class AdminSeedOptions
{
    public const string SectionName = "AdminSeed";

    public string? Email { get; set; }

    public string? Password { get; set; }

    public string FullName { get; set; } = "System Administrator";

    public string PhoneNumber { get; set; } = "01000000000";
}
