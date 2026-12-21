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
