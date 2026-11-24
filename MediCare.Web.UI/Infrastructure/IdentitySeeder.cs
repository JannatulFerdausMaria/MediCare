
using MediCare.Entities;
using Microsoft.AspNetCore.Identity;

namespace MediCare.Web.UI.Infrastructure;

public static class IdentitySeeder
{
    public static async Task SeedRolesAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<Role>>();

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
    }
}
