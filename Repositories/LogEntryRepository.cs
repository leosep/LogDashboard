using LogDashboardApp.Data;
using LogDashboardApp.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace LogDashboardApp.Repositories
{
    /// <summary>
    /// Enterprise-grade LogEntry repository using EF Core with proper query optimization,
    /// soft delete support, and logging.
    /// </summary>
    public class LogEntryRepository : ILogEntryRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<LogEntryRepository> _logger;

        public LogEntryRepository(
            ApplicationDbContext context,
            ILogger<LogEntryRepository> logger)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Add a new log entry to the database
        /// </summary>
        public async Task AddAsync(LogEntry log, CancellationToken cancellationToken = default)
        {
            try
            {
                // Audit fields (CreatedAt, Timestamp, IsDeleted) are set by ApplicationDbContext
                await _context.LogEntries.AddAsync(log, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogDebug("Added log entry with ID {LogId}", log.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add log entry: {Message}", log.Message);
                throw;
            }
        }

        /// <summary>
        /// Add multiple log entries in a batch (for high-throughput scenarios)
        /// </summary>
        public async Task AddBatchAsync(
            IEnumerable<LogEntry> logs,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var logList = logs.ToList();
                // Audit fields (CreatedAt, Timestamp, IsDeleted) are set by ApplicationDbContext

                await _context.LogEntries.AddRangeAsync(logList, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Added {Count} log entries in batch", logList.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add log entries in batch");
                throw;
            }
        }

        /// <summary>
        /// Get recent log entries with pagination
        /// </summary>
        public async Task<IEnumerable<LogEntry>> GetRecentAsync(
            int count = 100,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var logs = await _context.LogEntries
                    .Where(l => !l.IsDeleted) // Soft delete filter
                    .OrderByDescending(l => l.Timestamp)
                    .Take(count)
                    .AsNoTracking() // Performance optimization - no change tracking needed for read-only
                    .ToListAsync(cancellationToken);

                _logger.LogDebug("Retrieved {Count} recent log entries", logs.Count);
                return logs;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve recent log entries");
                throw;
            }
        }

        /// <summary>
        /// Get filtered log entries with multiple filter criteria
        /// </summary>
        public async Task<IEnumerable<LogEntry>> GetFilteredAsync(
            string? applicationName = null,
            string? logLevel = null,
            string? searchTerm = null,
            DateTime? startDate = null,
            DateTime? endDate = null,
            int page = 1,
            int pageSize = 100,
            CancellationToken cancellationToken = default)
        {
            try
            {
                IQueryable<LogEntry> query = _context.LogEntries
                    .Where(l => !l.IsDeleted); // Always filter soft deleted records

                // Apply filters
                if (!string.IsNullOrEmpty(applicationName))
                {
                    query = query.Where(l => l.ApplicationName == applicationName);
                }

                if (!string.IsNullOrEmpty(logLevel))
                {
                    query = query.Where(l => l.LogLevel == logLevel);
                }

                if (!string.IsNullOrEmpty(searchTerm))
                {
                    // Use EF.Functions.Like for case-insensitive search - more efficient than ToLower()
                    var term = $"%{searchTerm}%";
                    query = query.Where(l =>
                        EF.Functions.Like(l.Message, term) ||
                        EF.Functions.Like(l.Exception, term) ||
                        EF.Functions.Like(l.Properties, term));
                }

                if (startDate.HasValue)
                {
                    query = query.Where(l => l.Timestamp >= startDate.Value);
                }

                if (endDate.HasValue)
                {
                    query = query.Where(l => l.Timestamp <= endDate.Value);
                }

                // Apply pagination and ordering
                var logs = await query
                    .OrderByDescending(l => l.Timestamp)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .AsNoTracking()
                    .ToListAsync(cancellationToken);

                _logger.LogDebug("Retrieved {Count} filtered log entries (page {Page})", logs.Count, page);
                return logs;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve filtered log entries");
                throw;
            }
        }

        /// <summary>
        /// Get log entry by ID
        /// </summary>
        public async Task<LogEntry?> GetByIdAsync(
            long id,
            CancellationToken cancellationToken = default)
        {
            try
            {
                return await _context.LogEntries
                    .AsNoTracking()
                    .FirstOrDefaultAsync(l => l.Id == id && !l.IsDeleted, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve log entry by ID {LogId}", id);
                throw;
            }
        }

        /// <summary>
        /// Update an existing log entry
        /// </summary>
        public async Task UpdateAsync(
            LogEntry log,
            CancellationToken cancellationToken = default)
        {
            try
            {
                log.UpdatedAt = DateTime.UtcNow;
                _context.LogEntries.Update(log);
                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogDebug("Updated log entry with ID {LogId}", log.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update log entry {LogId}", log.Id);
                throw;
            }
        }

        /// <summary>
        /// Soft delete a log entry
        /// </summary>
        public async Task DeleteAsync(
            long id,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var log = await _context.LogEntries.FindAsync(new object[] { id }, cancellationToken);
                if (log != null)
                {
                    log.IsDeleted = true;
                    log.UpdatedAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync(cancellationToken);

                    _logger.LogDebug("Soft deleted log entry with ID {LogId}", id);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete log entry {LogId}", id);
                throw;
            }
        }

        /// <summary>
        /// Get count of log entries with optional filters
        /// </summary>
        public async Task<int> GetCountAsync(
            string? applicationName = null,
            string? logLevel = null,
            DateTime? startDate = null,
            DateTime? endDate = null,
            string? searchTerm = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                IQueryable<LogEntry> query = _context.LogEntries
                    .Where(l => !l.IsDeleted);

                if (!string.IsNullOrEmpty(applicationName))
                {
                    query = query.Where(l => l.ApplicationName == applicationName);
                }

                if (!string.IsNullOrEmpty(logLevel))
                {
                    query = query.Where(l => l.LogLevel == logLevel);
                }

                if (startDate.HasValue)
                {
                    query = query.Where(l => l.Timestamp >= startDate.Value);
                }

                if (endDate.HasValue)
                {
                    query = query.Where(l => l.Timestamp <= endDate.Value);
                }

                if (!string.IsNullOrEmpty(searchTerm))
                {
                    // Use EF.Functions.Like for case-insensitive search - more efficient than ToLower()
                    var term = $"%{searchTerm}%";
                    query = query.Where(l =>
                        EF.Functions.Like(l.Message, term) ||
                        EF.Functions.Like(l.Exception, term) ||
                        EF.Functions.Like(l.Properties, term));
                }

                return await query.CountAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get log entry count");
                throw;
            }
        }

        /// <summary>
        /// Get distinct application names for filtering
        /// </summary>
        public async Task<IEnumerable<string>> GetDistinctApplicationNamesAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                return await _context.LogEntries
                    .Where(l => !l.IsDeleted)
                    .Select(l => l.ApplicationName)
                    .Distinct()
                    .OrderBy(name => name)
                    .AsNoTracking()
                    .ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get distinct application names");
                throw;
            }
        }

        /// <summary>
        /// Get distinct log levels for filtering
        /// </summary>
        public async Task<IEnumerable<string>> GetDistinctLogLevelsAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                return await _context.LogEntries
                    .Where(l => !l.IsDeleted)
                    .Select(l => l.LogLevel)
                    .Distinct()
                    .OrderBy(level => level)
                    .AsNoTracking()
                    .ToListAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get distinct log levels");
                throw;
            }
        }

        /// <summary>
        /// Bulk delete log entries older than a specified date (for data retention policies)
        /// </summary>
        public async Task<int> BulkDeleteOlderThanAsync(
            DateTime cutoffDate,
            CancellationToken cancellationToken = default)
        {
            try
            {
                // Use soft delete for enterprise compliance
                var count = await _context.LogEntries
                    .Where(l => !l.IsDeleted && l.Timestamp < cutoffDate)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(l => l.IsDeleted, true)
                        .SetProperty(l => l.UpdatedAt, DateTime.UtcNow),
                        cancellationToken);

                _logger.LogInformation("Bulk deleted {Count} log entries older than {CutoffDate}", count, cutoffDate);
                return count;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to bulk delete old log entries");
                throw;
            }
        }
    }
}
