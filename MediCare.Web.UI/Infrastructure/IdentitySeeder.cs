using MediCare.Entities;
using Microsoft.AspNetCore.Identity;

namespace MediCare.Web.UI.Infrastructure;

public static class IdentitySeeder
{
    public static async Task SeedRolesAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<Role>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        string[] roles =
        {
            "SystemAdministrator",
            "BranchManager",
            "Doctor",
            "Receptionist",
            "Nurse",
            "Patient"
        };

        foreach (var roleName in roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var role = new Role
                {
                    Id = Guid.NewGuid().ToString(),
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

        // Create a development administrator account if it does not exist.
        const string adminEmail = "admin@medicare.local";
        const string adminPassword = "Admin@12345";

        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "System Administrator",
                PhoneNumber = "01000000000",
                EmailConfirmed = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var userResult = await userManager.CreateAsync(adminUser, adminPassword);

            if (!userResult.Succeeded)
            {
                var errors = string.Join(", ",
                    userResult.Errors.Select(e => e.Description));

                throw new InvalidOperationException(
                    $"Failed to create administrator account: {errors}");
            }
        }

        // Ensure the administrator has the required role.
        if (!await userManager.IsInRoleAsync(adminUser, "SystemAdministrator"))
        {
            var roleResult = await userManager.AddToRoleAsync(
                adminUser,
                "SystemAdministrator");

            if (!roleResult.Succeeded)
            {
                var errors = string.Join(", ",
                    roleResult.Errors.Select(e => e.Description));

                throw new InvalidOperationException(
                    $"Failed to assign administrator role: {errors}");
            }
        }
    }
}