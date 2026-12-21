using System.ComponentModel.DataAnnotations;
using ExpenseTracker.Api.Dtos;
using ExpenseTracker.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Api.Controllers;

[ApiController]
[Route("api/budgets")]
[Produces("application/json")]
public class BudgetsController(BudgetService service) : ControllerBase
{
    /// <summary>Lists the budgets of one month.</summary>
    [HttpGet]
    [ProducesResponseType<List<BudgetResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<List<BudgetResponse>> List(
        [FromQuery, Range(2000, 2100)] int year,
        [FromQuery, Range(1, 12)] int month) => service.ListAsync(year, month);

    /// <summary>Sets the spending limit of an expense category for a month (creates or replaces it).</summary>
    [HttpPut]
    [ProducesResponseType<BudgetResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<BudgetResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BudgetResponse>> Upsert(BudgetRequest request)
    {
        var (budget, created) = await service.UpsertAsync(request);
        return created ? StatusCode(StatusCodes.Status201Created, budget) : Ok(budget);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        await service.DeleteAsync(id);
        return NoContent();
    }
}
