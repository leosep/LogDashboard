using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LogDashboardApp.Models
{
    /// <summary>
    /// Enterprise-grade log entry entity with audit fields and proper EF Core configuration.
    /// </summary>
    [Table("LogEntries")]
    public class LogEntry
    {
        /// <summary>
        /// Primary key - using long for better performance with large datasets
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        /// <summary>
        /// Timestamp when the log was created - indexed for date range queries
        /// </summary>
        [Required]
        [Column(TypeName = "datetime2")]
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// Name of the application that generated the log - indexed for filtering
        /// </summary>
        [Required]
        [MaxLength(256)]
        [Column(TypeName = "nvarchar(256)")]
        public string ApplicationName { get; set; } = string.Empty;

        /// <summary>
        /// Log level (Information, Warning, Error, etc.) - indexed for filtering
        /// </summary>
        [Required]
        [MaxLength(50)]
        [Column(TypeName = "nvarchar(50)")]
        public string LogLevel { get; set; } = string.Empty;

        /// <summary>
        /// Log message content
        /// </summary>
        [MaxLength(4000)]
        [Column(TypeName = "nvarchar(4000)")]
        public string? Message { get; set; }

        /// <summary>
        /// Exception details if present - stored as NVARCHAR(MAX) for large exceptions
        /// </summary>
        [Column(TypeName = "nvarchar(max)")]
        public string? Exception { get; set; }

        /// <summary>
        /// Stack trace information for errors
        /// </summary>
        [Column(TypeName = "nvarchar(max)")]
        public string? StackTrace { get; set; }

        /// <summary>
        /// Additional JSON properties for structured logging
        /// </summary>
        [Column(TypeName = "nvarchar(max)")]
        public string? Properties { get; set; }

        /// <summary>
        /// Machine name where the log was generated
        /// </summary>
        [MaxLength(256)]
        [Column(TypeName = "nvarchar(256)")]
        public string? MachineName { get; set; }

        /// <summary>
        /// Audit field: When the record was created
        /// </summary>
        [Required]
        [Column(TypeName = "datetime2")]
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Audit field: When the record was last updated
        /// </summary>
        [Column(TypeName = "datetime2")]
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Soft delete flag for enterprise data retention
        /// </summary>
        [Required]
        public bool IsDeleted { get; set; }

        /// <summary>
        /// User ID who created this log entry (from authenticated user)
        /// </summary>
        [MaxLength(450)]
        [Column(TypeName = "nvarchar(450)")]
        public string? CreatedBy { get; set; }

        /// <summary>
        /// Constructor with default values for new entries
        /// </summary>
        public LogEntry()
        {
            Timestamp = DateTime.UtcNow;
            CreatedAt = DateTime.UtcNow;
            IsDeleted = false;
        }
    }
}
