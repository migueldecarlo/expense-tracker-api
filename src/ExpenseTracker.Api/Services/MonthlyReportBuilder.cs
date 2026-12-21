using ExpenseTracker.Api.Domain;
using ExpenseTracker.Api.Dtos;

namespace ExpenseTracker.Api.Services;

public record CategoryTotal(int CategoryId, string CategoryName, TransactionType Type, decimal Total);

public record CategoryBudget(int CategoryId, string CategoryName, decimal Limit);

/// <summary>Pure calculation of the monthly report, with no database, so it is easy to unit test.</summary>
public static class MonthlyReportBuilder
{
    public static MonthlyReport Build(
        int year,
        int month,
        IReadOnlyCollection<CategoryTotal> totals,
        IReadOnlyCollection<CategoryBudget> budgets)
    {
        var budgetByCategory = budgets.ToDictionary(b => b.CategoryId);

        var lines = totals
            .Select(t =>
            {
                decimal? limit = budgetByCategory.TryGetValue(t.CategoryId, out var b) ? b.Limit : null;
                return Line(t.CategoryId, t.CategoryName, t.Type, t.Total, limit);
            })
            .ToList();

        // A budgeted category with no spending yet still shows up, at 0%.
        var withoutSpending = budgets
            .Where(b => totals.All(t => t.CategoryId != b.CategoryId))
            .Select(b => Line(b.CategoryId, b.CategoryName, TransactionType.Expense, 0m, b.Limit));
        lines.AddRange(withoutSpending);

        var income = totals.Where(t => t.Type == TransactionType.Income).Sum(t => t.Total);
        var expenses = totals.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Total);

        var ordered = lines
            .OrderBy(l => l.Type)
            .ThenByDescending(l => l.Total)
            .ThenBy(l => l.CategoryName)
            .ToList();

        return new MonthlyReport(year, month, income, expenses, income - expenses, ordered);
    }

    private static CategoryReportLine Line(int id, string name, TransactionType type, decimal total, decimal? limit)
    {
        // Budgets only apply to expenses.
        if (type == TransactionType.Income) limit = null;
        return new CategoryReportLine(
            id, name, type, total, limit,
            BudgetRules.GetPercentUsed(total, limit),
            BudgetRules.GetStatus(total, limit));
    }
}
