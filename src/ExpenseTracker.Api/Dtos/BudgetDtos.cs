using System.ComponentModel.DataAnnotations;

namespace ExpenseTracker.Api.Dtos;

public record BudgetResponse(int Id, int CategoryId, string CategoryName, int Year, int Month, decimal Limit);

public record BudgetRequest(
    [Range(1, int.MaxValue)] int CategoryId,
    [Range(2000, 2100)] int Year,
    [Range(1, 12)] int Month,
    [Range(0.01, 1_000_000_000)] decimal Limit);
