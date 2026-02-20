using LogDashboardApp.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace LogDashboardApp.Services
{
    /// <summary>
    /// Service to seed default roles into the database
    /// </summary>
    public interface IRoleSeeder
    {
        Task SeedRolesAsync();
        Task SeedAdminUserAsync(UserManager<IdentityUser> userManager);
    }

    public class RoleSeeder : IRoleSeeder
    {
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILogger<RoleSeeder> _logger;

        public RoleSeeder(RoleManager<IdentityRole> roleManager, ILogger<RoleSeeder> logger)
        {
            _roleManager = roleManager;
            _logger = logger;
        }

        public async Task SeedRolesAsync()
        {
            try
            {
                // Seed Admin role
                if (!await _roleManager.RoleExistsAsync(ApplicationRoles.Admin))
                {
                    var adminRole = new IdentityRole(ApplicationRoles.Admin);
                    await _roleManager.CreateAsync(adminRole);
                    _logger.LogInformation("Created {RoleName} role", ApplicationRoles.Admin);
                }

                // Seed Auditor role
                if (!await _roleManager.RoleExistsAsync(ApplicationRoles.Auditor))
                {
                    var auditorRole = new IdentityRole(ApplicationRoles.Auditor);
                    await _roleManager.CreateAsync(auditorRole);
                    _logger.LogInformation("Created {RoleName} role", ApplicationRoles.Auditor);
                }

                // Seed Viewer role
                if (!await _roleManager.RoleExistsAsync(ApplicationRoles.Viewer))
                {
                    var viewerRole = new IdentityRole(ApplicationRoles.Viewer);
                    await _roleManager.CreateAsync(viewerRole);
                    _logger.LogInformation("Created {RoleName} role", ApplicationRoles.Viewer);
                }

                _logger.LogInformation("All roles seeded successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error seeding roles");
                throw;
            }
        }

        public async Task SeedAdminUserAsync(UserManager<IdentityUser> userManager)
        {
            try
            {
                // Get admin credentials from configuration - DO NOT hardcode in production
                var adminEmail = "admin@logdashboard.local";
                var adminPassword = Environment.GetEnvironmentVariable("ADMIN_INITIAL_PASSWORD") 
                    ?? "ChangeMe123!"; // Default - should be changed in production

                var existingUser = await userManager.FindByEmailAsync(adminEmail);
                if (existingUser == null)
                {
                    var adminUser = new IdentityUser
                    {
                        UserName = adminEmail,
                        Email = adminEmail,
                        EmailConfirmed = true
                    };

                    var result = await userManager.CreateAsync(adminUser, adminPassword);
                    if (result.Succeeded)
                    {
                        await userManager.AddToRoleAsync(adminUser, ApplicationRoles.Admin);
                        _logger.LogInformation("Created default admin user: {Email}", adminEmail);
                    }
                    else
                    {
                        _logger.LogWarning("Failed to create admin user: {Errors}", 
                            string.Join(", ", result.Errors.Select(e => e.Description)));
                    }
                }
                else
                {
                    // Ensure admin user has admin role
                    if (!await userManager.IsInRoleAsync(existingUser, ApplicationRoles.Admin))
                    {
                        await userManager.AddToRoleAsync(existingUser, ApplicationRoles.Admin);
                        _logger.LogInformation("Assigned Admin role to existing user: {Email}", adminEmail);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error seeding admin user");
            }
        }
    }
}
