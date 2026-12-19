using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Rapor isteğini ReportService'e iletir; hesaplama controller'da yapılmaz.
[ApiController]
[Authorize(Roles = StaffRoles.Manager)]
[Route("api/reports")]
public class ReportsController(ReportService service) : ControllerBase
{
    // range: week | month. date verilmezse bugünü içeren hafta/ay kullanılır.
    [HttpGet("getRevenueReport")]
    public ActionResult<RevenueReportDto> GetRevenue([FromQuery] string range = "month", [FromQuery] DateOnly? date = null)
    {
        return Ok(service.GetRevenue(range, date));
    }
}
