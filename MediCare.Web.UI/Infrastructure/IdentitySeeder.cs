using MediCare.Entities;
using MediCare.Framework;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace MediCare.Web.UI.Infrastructure;

public static class IdentitySeeder
{
    private const string AdminRole = AppRoles.SystemAdministrator;

    public static async Task SeedRolesAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<Role>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var logger = serviceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger(nameof(IdentitySeeder));

        // Fixed, short role Ids (Role.Id is text, so no migration is needed):
        // 1 = SystemAdministrator (Super Admin), 2 = BranchManager, 3 = Doctor, 4 = Receptionist,
        // 5 = Nurse, 6 = Patient, 7 = Accountant (Task 19). A missing role is created on start-up.
        var roles = AppRoles.RoleIds.Keys;

        foreach (var roleName in roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var role = new Role
                {
                    Id = AppRoles.RoleIds.TryGetValue(roleName, out var fixedId) ? fixedId : Guid.NewGuid().ToString(),
                    Name = roleName
                };

                var result = await roleManager.CreateAsync(role);

                if (!result.Succeeded)
                {
                    var errors = string.Join(", ",
                        result.Errors.Select(e => e.Description));

                    throw new InvalidOperationException(
                        $"Failed to create role '{roleName}': {errors}");
                }
            }
        }

        await SeedFirstAdministratorAsync(serviceProvider, userManager, logger);
    }

    /// <summary>
    /// Creates the first System Administrator only when the database has none.
    /// No email or password is written in code: they come from configuration
    /// (User Secrets in development, environment variables in production).
    /// </summary>
    private static async Task SeedFirstAdministratorAsync(
        IServiceProvider serviceProvider,
        UserManager<ApplicationUser> userManager,
        ILogger logger)
    {
        // 1. An administrator already exists: nothing to do.
        var existingAdmins = await userManager.GetUsersInRoleAsync(AdminRole);

        if (existingAdmins.Count > 0)
        {
            return;
        }

        var adminSeed = serviceProvider
            .GetRequiredService<IOptions<AdminSeedOptions>>()
            .Value;

        var hasEmail = !string.IsNullOrWhiteSpace(adminSeed.Email);
        var hasPassword = !string.IsNullOrWhiteSpace(adminSeed.Password);

        // 2. No administrator and nothing configured: skip, but warn clearly.
        if (!hasEmail && !hasPassword)
        {
            logger.LogWarning(
                "No System Administrator exists and 'AdminSeed' is not configured. " +
                "Add AdminSeed:Email and AdminSeed:Password to User Secrets " +
                "(right-click MediCare.Web.UI > Manage User Secrets) and restart the app.");
            return;
        }

        // 3. Only half configured: this is a mistake, stop with a clear message.
        if (!hasEmail || !hasPassword)
        {
            throw new InvalidOperationException(
                "'AdminSeed' is incomplete. Both AdminSeed:Email and AdminSeed:Password " +
                "are required in User Secrets to create the first administrator.");
        }

        var email = adminSeed.Email!.Trim();

        // 4. Create the account (or reuse it if the email is already registered).
        var adminUser = await userManager.FindByEmailAsync(email);

        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = email,
                Email = email,
                FullName = adminSeed.FullName,
                PhoneNumber = adminSeed.PhoneNumber,
                EmailConfirmed = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var userResult = await userManager.CreateAsync(adminUser, adminSeed.Password!);

            if (!userResult.Succeeded)
            {
                var errors = string.Join(", ",
                    userResult.Errors.Select(e => e.Description));

                throw new InvalidOperationException(
                    $"Failed to create the first administrator account: {errors}");
            }
        }

        var roleResult = await userManager.AddToRoleAsync(adminUser, AdminRole);

        if (!roleResult.Succeeded)
        {
            var errors = string.Join(", ",
                roleResult.Errors.Select(e => e.Description));

            throw new InvalidOperationException(
                $"Failed to assign administrator role: {errors}");
        }

        logger.LogInformation("First System Administrator account created: {Email}", email);
    }
}
