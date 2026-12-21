using ExpenseTracker.Api.Data;
using ExpenseTracker.Api.Domain;
using ExpenseTracker.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Services;

/// <summary>Income and expenses month by month in one year, written in LINQ.</summary>
public class YearlySummaryService(AppDbContext db)
{
    public async Task<YearlySummary> GetAsync(int year, int? categoryId)
    {
        var start = new DateOnly(year, 1, 1);
        var end = start.AddYears(1);

        var query = db.Transactions.AsNoTracking()
            .Where(t => t.Date >= start && t.Date < end);

        if (categoryId is not null)
            query = query.Where(t => t.CategoryId == categoryId);

        // EF Core turns this into one SQL query:
        // SELECT DATEPART(month, Date), Type, SUM(Amount) ... GROUP BY DATEPART(month, Date), Type
        var totals = await query
            .GroupBy(t => new { t.Date.Month, t.Type })
            .Select(g => new { g.Key.Month, g.Key.Type, Total = g.Sum(t => t.Amount) })
            .ToListAsync();

        // In memory: fill all 12 months, including months with no transactions.
        var months = Enumerable.Range(1, 12)
            .Select(month =>
            {
                var income = totals
                    .Where(t => t.Month == month && t.Type == TransactionType.Income)
                    .Sum(t => t.Total);
                var expenses = totals
                    .Where(t => t.Month == month && t.Type == TransactionType.Expense)
                    .Sum(t => t.Total);
                return new MonthSummary(month, income, expenses, income - expenses);
            })
            .ToList();

        var totalIncome = months.Sum(m => m.Income);
        var totalExpenses = months.Sum(m => m.Expenses);

        return new YearlySummary(year, categoryId, totalIncome, totalExpenses, totalIncome - totalExpenses, months);
    }
}
