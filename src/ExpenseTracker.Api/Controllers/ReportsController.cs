using System.ComponentModel.DataAnnotations;
using ExpenseTracker.Api.Domain;
using ExpenseTracker.Api.Dtos;
using ExpenseTracker.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Produces("application/json")]
public class ReportsController(
    ReportService monthly,
    YearlySummaryService yearly,
    CategoryRankingService ranking) : ControllerBase
{
    /// <summary>Income, expenses, balance and budget use per category for one month.</summary>
    [HttpGet("monthly")]
    [ProducesResponseType<MonthlyReport>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<MonthlyReport> Monthly(
        [FromQuery, Range(2000, 2100)] int year,
        [FromQuery, Range(1, 12)] int month) => monthly.GetMonthlyAsync(year, month);

    /// <summary>Income, expenses and balance for each month of a year (LINQ with GroupBy).</summary>
    [HttpGet("yearly")]
    [ProducesResponseType<YearlySummary>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<YearlySummary> Yearly(
        [FromQuery, Range(2000, 2100)] int year,
        [FromQuery] int? categoryId) => yearly.GetAsync(year, categoryId);

    /// <summary>Categories ranked by total in a period (stored procedure called with Dapper).</summary>
    [HttpGet("ranking")]
    [ProducesResponseType<CategoryRanking>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<CategoryRanking> Ranking(
        [FromQuery, Required] DateOnly? from,
        [FromQuery, Required] DateOnly? to,
        [FromQuery] TransactionType type = TransactionType.Expense,
        [FromQuery, Range(1, 50)] int top = 5) => ranking.GetAsync(from!.Value, to!.Value, type, top);
}
