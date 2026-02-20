using LogDashboardApp.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace LogDashboardApp.Repositories
{
    /// <summary>
    /// Repository interface for LogEntry operations with enterprise features.
    /// Supports soft delete, filtering, pagination, and data retention policies.
    /// </summary>
    public interface ILogEntryRepository
    {
        /// <summary>
        /// Add a new log entry to the database
        /// </summary>
        Task AddAsync(LogEntry log, CancellationToken cancellationToken = default);

        /// <summary>
        /// Add multiple log entries in a batch (for high-throughput scenarios)
        /// </summary>
        Task AddBatchAsync(IEnumerable<LogEntry> logs, CancellationToken cancellationToken = default);

        /// <summary>
        /// Get recent log entries ordered by timestamp descending
        /// </summary>
        Task<IEnumerable<LogEntry>> GetRecentAsync(int count = 100, CancellationToken cancellationToken = default);

        /// <summary>
        /// Get filtered log entries with multiple filter criteria and pagination
        /// </summary>
        Task<IEnumerable<LogEntry>> GetFilteredAsync(
            string? applicationName = null,
            string? logLevel = null,
            string? searchTerm = null,
            DateTime? startDate = null,
            DateTime? endDate = null,
            int page = 1,
            int pageSize = 100,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Get log entry by ID
        /// </summary>
        Task<LogEntry?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Update an existing log entry
        /// </summary>
        Task UpdateAsync(LogEntry log, CancellationToken cancellationToken = default);

        /// <summary>
        /// Soft delete a log entry (marks as deleted without removing from database)
        /// </summary>
        Task DeleteAsync(long id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Get count of log entries with optional filters
        /// </summary>
        Task<int> GetCountAsync(
            string? applicationName = null,
            string? logLevel = null,
            DateTime? startDate = null,
            DateTime? endDate = null,
            string? searchTerm = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Get distinct application names for filtering dropdowns
        /// </summary>
        Task<IEnumerable<string>> GetDistinctApplicationNamesAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Get distinct log levels for filtering dropdowns
        /// </summary>
        Task<IEnumerable<string>> GetDistinctLogLevelsAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Bulk delete log entries older than a specified date (for data retention policies)
        /// </summary>
        Task<int> BulkDeleteOlderThanAsync(DateTime cutoffDate, CancellationToken cancellationToken = default);
    }
}
