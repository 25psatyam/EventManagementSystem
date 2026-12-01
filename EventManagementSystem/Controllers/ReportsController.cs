using EventManagementSystem.Models;
using EventManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagementSystem.Controllers
{
    [Route("api/[controller]")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
    public class ReportsController : ApiControllerBase
    {
        private readonly IReportService _reportService;

        public ReportsController(IReportService reportService)
        {
            _reportService = reportService;
        }

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
        {
            if (CurrentUserId is null) return Unauthorized();
            var result = await _reportService.GetDashboardAsync(CurrentUserId, IsAdmin, cancellationToken);
            return FromServiceResult(result);
        }

        [HttpGet("attendance")]
        public async Task<IActionResult> GetAllAttendance(CancellationToken cancellationToken)
        {
            if (CurrentUserId is null) return Unauthorized();
            var result = await _reportService.GetAllAttendanceAsync(CurrentUserId, IsAdmin, cancellationToken);
            return FromServiceResult(result);
        }

        [HttpGet("attendance/{eventId:int}")]
        public async Task<IActionResult> GetEventAttendance(int eventId, CancellationToken cancellationToken)
        {
            if (CurrentUserId is null) return Unauthorized();
            var result = await _reportService.GetEventAttendanceAsync(eventId, CurrentUserId, IsAdmin, cancellationToken);
            return FromServiceResult(result);
        }
    }
}
