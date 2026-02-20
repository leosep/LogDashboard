using LogDashboardApp.Models;
using LogDashboardApp.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace LogDashboardApp.Controllers
{
    [Authorize]
    // Allow Admin, Auditor, and Viewer roles to access dashboard
    public class DashboardController : Controller
    {
        private readonly ILogEntryRepository _logRepository;

        public DashboardController(ILogEntryRepository logRepository)
        {
            _logRepository = logRepository;
        }

        public async Task<IActionResult> Index(
            string? applicationName, 
            string? logLevel, 
            string? searchTerm,
            int page = 1,
            int pageSize = 20)
        {
            // Ensure valid pagination values
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 100) pageSize = 100;

            ViewBag.ApplicationName = applicationName;
            ViewBag.LogLevel = logLevel;
            ViewBag.SearchTerm = searchTerm;
            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;

            // Get paginated and filtered logs
            var logs = await _logRepository.GetFilteredAsync(
                applicationName, 
                logLevel, 
                searchTerm,
                null, null,
                page, 
                pageSize);

            // Get total count for pagination
            var totalCount = await _logRepository.GetCountAsync(
                applicationName, 
                logLevel,
                null, null,
                searchTerm);
            
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = totalCount > 0 ? (int)System.Math.Ceiling(totalCount / (double)pageSize) : 0;
            ViewBag.StartRecord = totalCount > 0 ? ((page - 1) * pageSize) + 1 : 0;
            ViewBag.EndRecord = System.Math.Min(page * pageSize, totalCount);

            // Get filter options for dropdowns
            ViewBag.ApplicationNames = await _logRepository.GetDistinctApplicationNamesAsync();
            ViewBag.LogLevels = await _logRepository.GetDistinctLogLevelsAsync();

            return View(logs);
        }
    }
}
