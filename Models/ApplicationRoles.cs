using Microsoft.AspNetCore.Identity;

namespace LogDashboardApp.Models
{
    /// <summary>
    /// Application roles for Role-Based Access Control (RBAC)
    /// </summary>
    public static class ApplicationRoles
    {
        /// <summary>
        /// Administrator role - full access to all features
        /// </summary>
        public const string Admin = "Admin";

        /// <summary>
        /// Auditor role - read-only access with audit log viewing
        /// </summary>
        public const string Auditor = "Auditor";

        /// <summary>
        /// Viewer role - read-only access to dashboard
        /// </summary>
        public const string Viewer = "Viewer";

        /// <summary>
        /// Get all roles as an array
        /// </summary>
        public static string[] GetAllRoles() => new[] { Admin, Auditor, Viewer };
    }

    /// <summary>
    /// Application role entity
    /// </summary>
    public class ApplicationRole : IdentityRole
    {
        /// <summary>
        /// Role description for UI display
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// When the role was created
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
