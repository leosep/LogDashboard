using LogDashboardApp.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace LogDashboardApp.Data
{
    /// <summary>
    /// Enterprise-grade ApplicationDbContext with proper entity configurations,
    /// indexes, soft delete support, and audit trail.
    /// </summary>
    public class ApplicationDbContext : IdentityDbContext
    {
        private readonly ILogger<ApplicationDbContext>? _logger;

        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options,
            ILogger<ApplicationDbContext>? logger = null)
            : base(options)
        {
            _logger = logger;
        }

        /// <summary>
        /// LogEntries DbSet for managing log data
        /// </summary>
        public DbSet<LogEntry> LogEntries { get; set; } = null!;

        /// <summary>
        /// AuditLogs DbSet for tracking all user actions - banking compliance requirement
        /// </summary>
        public DbSet<AuditLog> AuditLogs { get; set; } = null!;

        /// <summary>
        /// Configure the model with Fluent API for enterprise features
        /// </summary>
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Configure LogEntry entity with enterprise-grade settings
            ConfigureLogEntryEntity(builder);

            // Configure AuditLog entity for banking compliance
            ConfigureAuditLogEntity(builder);
        }

        private void ConfigureLogEntryEntity(ModelBuilder builder)
        {
            var entity = builder.Entity<LogEntry>();

            // Primary key configuration
            entity.HasKey(e => e.Id)
                .HasName("PK_LogEntries_Id");

            // Configure indexes for common query patterns - critical for performance
            entity.HasIndex(e => e.Timestamp)
                .HasDatabaseName("IX_LogEntries_Timestamp");

            entity.HasIndex(e => e.ApplicationName)
                .HasDatabaseName("IX_LogEntries_ApplicationName");

            entity.HasIndex(e => e.LogLevel)
                .HasDatabaseName("IX_LogEntries_LogLevel");

            // Composite index for common filtered queries
            entity.HasIndex(e => new { e.ApplicationName, e.Timestamp })
                .HasDatabaseName("IX_LogEntries_ApplicationName_Timestamp");

            // Composite index for dashboard queries
            entity.HasIndex(e => new { e.LogLevel, e.Timestamp })
                .HasDatabaseName("IX_LogEntries_LogLevel_Timestamp");

            // Index for soft delete queries (common in enterprise apps)
            entity.HasIndex(e => e.IsDeleted)
                .HasDatabaseName("IX_LogEntries_IsDeleted");

            // Configure string columns with proper sizing
            entity.Property(e => e.ApplicationName)
                .IsRequired()
                .HasMaxLength(256)
                .HasColumnType("nvarchar(256)");

            entity.Property(e => e.LogLevel)
                .IsRequired()
                .HasMaxLength(50)
                .HasColumnType("nvarchar(50)");

            entity.Property(e => e.Message)
                .HasMaxLength(4000)
                .HasColumnType("nvarchar(4000)");

            entity.Property(e => e.Exception)
                .HasColumnType("nvarchar(max)");

            entity.Property(e => e.StackTrace)
                .HasColumnType("nvarchar(max)");

            entity.Property(e => e.Properties)
                .HasColumnType("nvarchar(max)");

            entity.Property(e => e.MachineName)
                .HasMaxLength(256)
                .HasColumnType("nvarchar(256)");

            entity.Property(e => e.CreatedBy)
                .HasMaxLength(450)
                .HasColumnType("nvarchar(450)");

            // Configure timestamp columns
            entity.Property(e => e.Timestamp)
                .IsRequired()
                .HasColumnType("datetime2");

            entity.Property(e => e.CreatedAt)
                .IsRequired()
                .HasColumnType("datetime2");

            entity.Property(e => e.UpdatedAt)
                .HasColumnType("datetime2");

            // Configure soft delete behavior
            entity.Property(e => e.IsDeleted)
                .IsRequired()
                .HasDefaultValue(false);

            // Configure default values
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            _logger?.LogDebug("LogEntry entity configured with enterprise indexes");
        }

        /// <summary>
        /// Configure AuditLog entity for banking compliance
        /// </summary>
        private void ConfigureAuditLogEntity(ModelBuilder builder)
        {
            var entity = builder.Entity<AuditLog>();

            // Primary key configuration
            entity.HasKey(e => e.Id)
                .HasName("PK_AuditLogs_Id");

            // Configure indexes for common audit query patterns
            entity.HasIndex(e => e.UserId)
                .HasDatabaseName("IX_AuditLogs_UserId");

            entity.HasIndex(e => e.Timestamp)
                .HasDatabaseName("IX_AuditLogs_Timestamp");

            entity.HasIndex(e => e.Action)
                .HasDatabaseName("IX_AuditLogs_Action");

            // Composite indexes for audit queries
            entity.HasIndex(e => new { e.UserId, e.Timestamp })
                .HasDatabaseName("IX_AuditLogs_UserId_Timestamp");

            entity.HasIndex(e => new { e.EntityType, e.EntityId })
                .HasDatabaseName("IX_AuditLogs_EntityType_EntityId");

            // Configure string columns with proper sizing
            entity.Property(e => e.UserId)
                .HasMaxLength(450)
                .HasColumnType("nvarchar(450)");

            entity.Property(e => e.UserName)
                .HasMaxLength(256)
                .HasColumnType("nvarchar(256)");

            entity.Property(e => e.Action)
                .IsRequired()
                .HasMaxLength(100)
                .HasColumnType("nvarchar(100)");

            entity.Property(e => e.EntityType)
                .HasMaxLength(256)
                .HasColumnType("nvarchar(256)");

            entity.Property(e => e.EntityId)
                .HasMaxLength(450)
                .HasColumnType("nvarchar(450)");

            entity.Property(e => e.OldValues)
                .HasColumnType("nvarchar(max)");

            entity.Property(e => e.NewValues)
                .HasColumnType("nvarchar(max)");

            entity.Property(e => e.IpAddress)
                .HasMaxLength(64)
                .HasColumnType("nvarchar(64)");

            entity.Property(e => e.UserAgent)
                .HasMaxLength(512)
                .HasColumnType("nvarchar(512)");

            entity.Property(e => e.ErrorMessage)
                .HasMaxLength(2000)
                .HasColumnType("nvarchar(2000)");

            // Configure timestamp
            entity.Property(e => e.Timestamp)
                .IsRequired()
                .HasColumnType("datetime2");

            _logger?.LogDebug("AuditLog entity configured for banking compliance");
        }

        /// <summary>
        /// Override SaveChanges to implement soft delete and audit trail
        /// </summary>
        public override int SaveChanges()
        {
            ApplyAuditFields();
            return base.SaveChanges();
        }

        /// <summary>
        /// Override SaveChangesAsync to implement soft delete and audit trail
        /// </summary>
        public override async Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            ApplyAuditFields();
            return await base.SaveChangesAsync(cancellationToken);
        }

        /// <summary>
        /// Apply audit fields before saving changes
        /// </summary>
        private void ApplyAuditFields()
        {
            var entries = ChangeTracker.Entries<LogEntry>();

            foreach (var entry in entries)
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        entry.Entity.CreatedAt = DateTime.UtcNow;
                        entry.Entity.Timestamp = DateTime.UtcNow;
                        break;

                    case EntityState.Modified:
                        entry.Entity.UpdatedAt = DateTime.UtcNow;
                        break;

                    case EntityState.Deleted:
                        // Implement soft delete instead of hard delete
                        entry.Entity.IsDeleted = true;
                        entry.Entity.UpdatedAt = DateTime.UtcNow;
                        entry.State = EntityState.Modified;
                        break;
                }
            }
        }
    }
}
