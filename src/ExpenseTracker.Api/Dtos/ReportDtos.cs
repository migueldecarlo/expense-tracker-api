using ExpenseTracker.Api.Domain;

namespace ExpenseTracker.Api.Dtos;

public record MonthlyReport(
    int Year,
    int Month,
    decimal TotalIncome,
    decimal TotalExpenses,
    decimal Balance,
    IReadOnlyList<CategoryReportLine> Categories);

public record CategoryReportLine(
    int CategoryId,
    string CategoryName,
    TransactionType Type,
    decimal Total,
    decimal? BudgetLimit,
    decimal? PercentUsed,
    BudgetStatus BudgetStatus);

/// <summary>One row of the stored procedure result. Property names match the SQL columns (Dapper maps by name).</summary>
public record CategoryRankingLine
{
    public int Position { get; init; }
    public int CategoryId { get; init; }
    public required string CategoryName { get; init; }
    public decimal Total { get; init; }
    public int TransactionCount { get; init; }
    public decimal PercentOfTotal { get; init; }
    public decimal AverageAmount { get; init; }
}

public record CategoryRanking(
    DateOnly From,
    DateOnly To,
    TransactionType Type,
    IReadOnlyList<CategoryRankingLine> Categories);

public record YearlySummary(
    int Year,
    int? CategoryId,
    decimal TotalIncome,
    decimal TotalExpenses,
    decimal Balance,
    IReadOnlyList<MonthSummary> Months);

public record MonthSummary(int Month, decimal Income, decimal Expenses, decimal Balance);
