using System.ComponentModel.DataAnnotations;

namespace LogDashboardApp.Models
{
    public class LogEntryDto
    {
        [Required(ErrorMessage = "Application name is required")]
        [StringLength(256, ErrorMessage = "Application name cannot exceed 256 characters")]
        public string ApplicationName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Log level is required")]
        [StringLength(50, ErrorMessage = "Log level cannot exceed 50 characters")]
        public string LogLevel { get; set; } = string.Empty;

        [Required(ErrorMessage = "Message is required")]
        [StringLength(4000, ErrorMessage = "Message cannot exceed 4000 characters")]
        public string Message { get; set; } = string.Empty;

        public string? Exception { get; set; }

        public string? StackTrace { get; set; }

        public string? Properties { get; set; }

        [StringLength(256, ErrorMessage = "Machine name cannot exceed 256 characters")]
        public string? MachineName { get; set; }
    }
}