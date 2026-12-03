using EventFlow.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventFlow.Api.Controllers;

[Authorize(Roles = "Organiser,SuperAdmin")]
[Route("api/reports")]
public class ReportsController : ApiControllerBase
{
    private readonly ReportService _reportService;

    public ReportsController(ReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary() =>
        Ok(await _reportService.GetSummaryAsync(GetUserId(), GetUserRole()));

    [HttpGet("attendance")]
    public async Task<IActionResult> GetAttendance([FromQuery] Guid? eventId) =>
        Ok(await _reportService.GetAttendanceReportAsync(GetUserId(), GetUserRole(), eventId));
}
