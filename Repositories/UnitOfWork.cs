using LogDashboardApp.Data;
using LogDashboardApp.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace LogDashboardApp.Repositories
{
    /// <summary>
    /// Unit of Work interface for enterprise data access pattern.
    /// Provides a single point of contact for all database operations.
    /// </summary>
    public interface IUnitOfWork : IDisposable
    {
        /// <summary>
        /// LogEntry repository for log data operations
        /// </summary>
        ILogEntryRepository LogEntries { get; }

        /// <summary>
        /// Begin a new database transaction
        /// </summary>
        Task BeginTransactionAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Commit the current transaction
        /// </summary>
        Task CommitTransactionAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Rollback the current transaction
        /// </summary>
        Task RollbackTransactionAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Save all pending changes to the database
        /// </summary>
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Implementation of Unit of Work with transaction support and logging
    /// </summary>
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;
        private readonly ILoggerFactory _loggerFactory;
        private ILogEntryRepository? _logEntryRepository;

        public UnitOfWork(
            ApplicationDbContext context,
            ILoggerFactory loggerFactory)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _loggerFactory = loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory));
        }

        /// <summary>
        /// Get or create the LogEntry repository
        /// </summary>
        public ILogEntryRepository LogEntries
        {
            get
            {
                if (_logEntryRepository == null)
                {
                    var logger = _loggerFactory.CreateLogger<LogEntryRepository>();
                    _logEntryRepository = new LogEntryRepository(_context, logger);
                }
                return _logEntryRepository;
            }
        }

        /// <summary>
        /// Begin a new database transaction
        /// </summary>
        public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            if (_context.Database.CurrentTransaction == null)
            {
                await _context.Database.BeginTransactionAsync(cancellationToken);
            }
        }

        /// <summary>
        /// Commit the current transaction
        /// </summary>
        public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
        {
            if (_context.Database.CurrentTransaction != null)
            {
                await _context.Database.CommitTransactionAsync(cancellationToken);
            }
        }

        /// <summary>
        /// Rollback the current transaction
        /// </summary>
        public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
        {
            if (_context.Database.CurrentTransaction != null)
            {
                await _context.Database.RollbackTransactionAsync(cancellationToken);
            }
        }

        /// <summary>
        /// Save all pending changes with retry policy for transient failures
        /// </summary>
        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            var retryCount = 3;
            var delay = TimeSpan.FromMilliseconds(200);

            for (int i = 0; i < retryCount; i++)
            {
                try
                {
                    return await _context.SaveChangesAsync(cancellationToken);
                }
                catch (Exception ex) when (IsTransientError(ex))
                {
                    await Task.Delay(delay * (i + 1), cancellationToken);
                }
            }

            throw new InvalidOperationException($"Failed to save changes after {retryCount} retries");
        }

        /// <summary>
        /// Check if the exception is a transient database error
        /// </summary>
        private bool IsTransientError(Exception ex)
        {
            return ex.Message.Contains("timeout", StringComparison.OrdinalIgnoreCase) ||
                   ex.Message.Contains("deadlock", StringComparison.OrdinalIgnoreCase) ||
                   ex.Message.Contains("connection", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Dispose of the unit of work resources
        /// Note: DbContext is NOT disposed here as it's managed by the DI container
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                // DbContext is managed by DI container - do not dispose here
                // Only dispose if this UnitOfWork created its own resources
            }
        }
    }
}
