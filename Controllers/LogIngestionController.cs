using LogDashboardApp.Models;
using LogDashboardApp.Repositories;
using LogDashboardApp.Services;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;
using LogDashboardApp.Filters;

namespace LogDashboardApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [ApiKeyAuthFilter]
    public class LogIngestionController : ControllerBase
    {
        private readonly ILogEntryRepository _logRepository;
        private readonly IAuditService _auditService;

        public LogIngestionController(ILogEntryRepository logRepository, IAuditService auditService)
        {
            _logRepository = logRepository;
            _auditService = auditService;
        }

        [HttpPost]
        public async Task<IActionResult> Post([FromBody] LogEntryDto logDto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                // Map DTO to database model
                // Note: Timestamp is set by ApplicationDbContext.ApplyAuditFields()
                var logEntry = new LogEntry
                {
                    ApplicationName = logDto.ApplicationName,
                    LogLevel = logDto.LogLevel,
                    Message = logDto.Message,
                    Exception = logDto.Exception,
                    StackTrace = logDto.StackTrace,
                    Properties = logDto.Properties,
                    MachineName = logDto.MachineName ?? Environment.MachineName
                };

                await _logRepository.AddAsync(logEntry, cancellationToken);

                // Audit log for API ingestion - log entry ID is now available after save
                await _auditService.LogCreateAsync(
                    "API",
                    "LogIngestion",
                    "LogEntry",
                    logEntry.Id.ToString(),
                    logDto,
                    HttpContext,
                    cancellationToken);

                return Ok();
            }
            catch (Exception ex)
            {
                // Audit log for failed ingestion
                await _auditService.LogActionAsync(
                    "API",
                    "LogIngestion",
                    "CREATE_LOGENTRY_FAILED",
                    "LogEntry",
                    null,
                    null,
                    logDto,
                    HttpContext,
                    false,
                    ex.Message,
                    cancellationToken);

                return StatusCode(500, new { message = "Error processing log entry" });
            }
        }
    }
}
