using EventManagementSystem.Models;
using Microsoft.AspNetCore.Identity;

namespace EventManagementSystem.Data
{
    /// <summary>
    /// Seeds built-in roles and optional initial admin/demo accounts from configuration.
    /// </summary>
    public static class DbSeeder
    {
        public static async Task SeedRolesAndAdminAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            var logger = serviceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

            foreach (var role in AppRoles.All)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var roleResult = await roleManager.CreateAsync(new IdentityRole(role));
                    if (!roleResult.Succeeded)
                    {
                        logger.LogWarning("Failed to create role {Role}: {Errors}",
                            role, string.Join(", ", roleResult.Errors.Select(e => e.Description)));
                    }
                }
            }

            var adminEmail = configuration["SeedAdmin:Email"];
            var adminPassword = configuration["SeedAdmin:Password"];
            var adminName = configuration["SeedAdmin:FullName"] ?? "Platform Super Admin";

            if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
            {
                var existingAdmin = await userManager.FindByEmailAsync(adminEmail);
                if (existingAdmin is null)
                {
                    var adminUser = new ApplicationUser
                    {
                        UserName = adminEmail,
                        Email = adminEmail,
                        FullName = adminName,
                        Department = "Administration",
                        EmailConfirmed = true,
                        IsActive = true
                    };

                    var createResult = await userManager.CreateAsync(adminUser, adminPassword);
                    if (createResult.Succeeded)
                    {
                        await userManager.AddToRoleAsync(adminUser, AppRoles.Admin);
                        logger.LogInformation("Seeded initial Admin account ({Email}).", adminEmail);
                    }
                    else
                    {
                        logger.LogWarning("Failed to seed Admin account: {Errors}",
                            string.Join(", ", createResult.Errors.Select(e => e.Description)));
                    }
                }
                else if (!await userManager.IsInRoleAsync(existingAdmin, AppRoles.Admin))
                {
                    await userManager.AddToRoleAsync(existingAdmin, AppRoles.Admin);
                }
            }
        }
    }
}
