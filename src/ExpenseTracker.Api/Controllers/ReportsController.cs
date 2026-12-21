using System.ComponentModel.DataAnnotations;
using ExpenseTracker.Api.Dtos;
using ExpenseTracker.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Produces("application/json")]
public class ReportsController(ReportService service) : ControllerBase
{
    /// <summary>Income, expenses, balance and budget use per category for one month.</summary>
    [HttpGet("monthly")]
    [ProducesResponseType<MonthlyReport>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<MonthlyReport> Monthly(
        [FromQuery, Range(2000, 2100)] int year,
        [FromQuery, Range(1, 12)] int month) => service.GetMonthlyAsync(year, month);
}
