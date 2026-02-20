using System;

namespace LogDashboardApp.Models
{
    /// <summary>
    /// Audit log entity for tracking all user actions - critical for banking compliance
    /// </summary>
    public class AuditLog
    {
        public long Id { get; set; }
        
        /// <summary>
        /// User who performed the action
        /// </summary>
        public string? UserId { get; set; }
        
        /// <summary>
        /// User's username
        /// </summary>
        public string? UserName { get; set; }
        
        /// <summary>
        /// Type of action performed
        /// </summary>
        public string Action { get; set; } = string.Empty;
        
        /// <summary>
        /// Controller or service where action occurred
        /// </summary>
        public string? EntityType { get; set; }
        
        /// <summary>
        /// ID of the entity affected
        /// </summary>
        public string? EntityId { get; set; }
        
        /// <summary>
        /// Old value (for updates)
        /// </summary>
        public string? OldValues { get; set; }
        
        /// <summary>
        /// New value (for updates/creates)
        /// </summary>
        public string? NewValues { get; set; }
        
        /// <summary>
        /// IP address of the user
        /// </summary>
        public string? IpAddress { get; set; }
        
        /// <summary>
        /// User agent/browser information
        /// </summary>
        public string? UserAgent { get; set; }
        
        /// <summary>
        /// Timestamp of the action
        /// </summary>
        public DateTime Timestamp { get; set; }
        
        /// <summary>
        /// Whether the action was successful
        /// </summary>
        public bool IsSuccess { get; set; }
        
        /// <summary>
        /// Error message if action failed
        /// </summary>
        public string? ErrorMessage { get; set; }
    }
}
