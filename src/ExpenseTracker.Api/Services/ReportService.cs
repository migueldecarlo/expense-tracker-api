using ExpenseTracker.Api.Data;
using ExpenseTracker.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Services;

public class ReportService(AppDbContext db)
{
    public async Task<MonthlyReport> GetMonthlyAsync(int year, int month)
    {
        var start = new DateOnly(year, month, 1);
        var end = start.AddMonths(1);

        // The sum per category runs in SQL Server (GROUP BY), not in memory.
        var totals = await db.Transactions.AsNoTracking()
            .Where(t => t.Date >= start && t.Date < end)
            .GroupBy(t => new { t.CategoryId, t.Category.Name, t.Type })
            .Select(g => new CategoryTotal(g.Key.CategoryId, g.Key.Name, g.Key.Type, g.Sum(t => t.Amount)))
            .ToListAsync();

        var budgets = await db.Budgets.AsNoTracking()
            .Where(b => b.Year == year && b.Month == month)
            .Select(b => new CategoryBudget(b.CategoryId, b.Category.Name, b.Limit))
            .ToListAsync();

        return MonthlyReportBuilder.Build(year, month, totals, budgets);
    }
}
