using LogDashboardApp.Data;
using LogDashboardApp.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace LogDashboardApp.Services
{
    /// <summary>
    /// Service for logging all user actions - critical for banking compliance
    /// </summary>
    public interface IAuditService
    {
        Task LogActionAsync(
            string userId,
            string userName,
            string action,
            string? entityType = null,
            string? entityId = null,
            object? oldValues = null,
            object? newValues = null,
            HttpContext? httpContext = null,
            bool isSuccess = true,
            string? errorMessage = null,
            CancellationToken cancellationToken = default);

        Task LogLoginAsync(string userId, string userName, HttpContext httpContext, bool isSuccess, string? errorMessage = null, CancellationToken cancellationToken = default);
        Task LogLogoutAsync(string userId, string userName, HttpContext httpContext, CancellationToken cancellationToken = default);
        Task LogCreateAsync(string userId, string userName, string entityType, string entityId, object? newValues, HttpContext httpContext, CancellationToken cancellationToken = default);
        Task LogUpdateAsync(string userId, string userName, string entityType, string entityId, object? oldValues, object? newValues, HttpContext httpContext, CancellationToken cancellationToken = default);
        Task LogDeleteAsync(string userId, string userName, string entityType, string entityId, object? oldValues, HttpContext httpContext, CancellationToken cancellationToken = default);
    }

    public class AuditService : IAuditService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AuditService> _logger;

        public AuditService(ApplicationDbContext context, ILogger<AuditService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task LogActionAsync(
            string userId,
            string userName,
            string action,
            string? entityType = null,
            string? entityId = null,
            object? oldValues = null,
            object? newValues = null,
            HttpContext? httpContext = null,
            bool isSuccess = true,
            string? errorMessage = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var auditLog = new AuditLog
                {
                    UserId = userId,
                    UserName = userName,
                    Action = action,
                    EntityType = entityType,
                    EntityId = entityId,
                    OldValues = oldValues != null ? JsonSerializer.Serialize(oldValues) : null,
                    NewValues = newValues != null ? JsonSerializer.Serialize(newValues) : null,
                    IpAddress = httpContext?.Connection.RemoteIpAddress?.ToString(),
                    UserAgent = httpContext?.Request.Headers.TryGetValue("User-Agent", out var ua) == true ? ua.ToString() : null,
                    Timestamp = DateTime.UtcNow,
                    IsSuccess = isSuccess,
                    ErrorMessage = errorMessage
                };

                _context.AuditLogs.Add(auditLog);
                await _context.SaveChangesAsync(cancellationToken);
                
                _logger.LogInformation("Audit: {Action} by {UserName} on {EntityType}:{EntityId}", 
                    action, userName, entityType, entityId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to write audit log");
            }
        }

        public async Task LogLoginAsync(string userId, string userName, HttpContext httpContext, bool isSuccess, string? errorMessage = null, CancellationToken cancellationToken = default)
        {
            await LogActionAsync(
                userId,
                userName,
                isSuccess ? "USER_LOGIN_SUCCESS" : "USER_LOGIN_FAILED",
                null, null, null, null,
                httpContext, isSuccess, errorMessage, cancellationToken);
        }

        public async Task LogLogoutAsync(string userId, string userName, HttpContext httpContext, CancellationToken cancellationToken = default)
        {
            await LogActionAsync(userId, userName, "USER_LOGOUT", null, null, null, null, httpContext, true, null, cancellationToken);
        }

        public async Task LogCreateAsync(string userId, string userName, string entityType, string entityId, object? newValues, HttpContext httpContext, CancellationToken cancellationToken = default)
        {
            var action = string.IsNullOrEmpty(entityType) ? "CREATE_ENTITY" : $"CREATE_{entityType.ToUpper()}";
            await LogActionAsync(userId, userName, action, entityType, entityId, null, newValues, httpContext, true, null, cancellationToken);
        }

        public async Task LogUpdateAsync(string userId, string userName, string entityType, string entityId, object? oldValues, object? newValues, HttpContext httpContext, CancellationToken cancellationToken = default)
        {
            var action = string.IsNullOrEmpty(entityType) ? "UPDATE_ENTITY" : $"UPDATE_{entityType.ToUpper()}";
            await LogActionAsync(userId, userName, action, entityType, entityId, oldValues, newValues, httpContext, true, null, cancellationToken);
        }

        public async Task LogDeleteAsync(string userId, string userName, string entityType, string entityId, object? oldValues, HttpContext httpContext, CancellationToken cancellationToken = default)
        {
            var action = string.IsNullOrEmpty(entityType) ? "DELETE_ENTITY" : $"DELETE_{entityType.ToUpper()}";
            await LogActionAsync(userId, userName, action, entityType, entityId, oldValues, null, httpContext, true, null, cancellationToken);
        }
    }
}
