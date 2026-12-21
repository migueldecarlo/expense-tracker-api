using ExpenseTracker.Api.Data;
using ExpenseTracker.Api.Domain;
using ExpenseTracker.Api.Dtos;
using ExpenseTracker.Api.Errors;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Services;

public class BudgetService(AppDbContext db)
{
    public async Task<List<BudgetResponse>> ListAsync(int year, int month) =>
        await db.Budgets.AsNoTracking()
            .Where(b => b.Year == year && b.Month == month)
            .OrderBy(b => b.Category.Name)
            .Select(b => new BudgetResponse(b.Id, b.CategoryId, b.Category.Name, b.Year, b.Month, b.Limit))
            .ToListAsync();

    /// <summary>Creates the budget for that category and month, or updates it if it exists.</summary>
    public async Task<(BudgetResponse Budget, bool Created)> UpsertAsync(BudgetRequest request)
    {
        var category = await db.Categories.FindAsync(request.CategoryId)
            ?? throw new BusinessRuleException($"Category {request.CategoryId} does not exist.");
        if (category.Type != TransactionType.Expense)
            throw new BusinessRuleException("Budgets can only be set for expense categories.");

        var budget = await db.Budgets.FirstOrDefaultAsync(b =>
            b.CategoryId == request.CategoryId && b.Year == request.Year && b.Month == request.Month);

        var created = budget is null;
        if (budget is null)
        {
            budget = new Budget { CategoryId = category.Id, Year = request.Year, Month = request.Month };
            db.Budgets.Add(budget);
        }
        budget.Limit = request.Limit;

        await db.SaveChangesAsync();
        return (new BudgetResponse(budget.Id, category.Id, category.Name, budget.Year, budget.Month, budget.Limit), created);
    }

    public async Task DeleteAsync(int id)
    {
        var deleted = await db.Budgets.Where(b => b.Id == id).ExecuteDeleteAsync();
        if (deleted == 0) throw new NotFoundException($"Budget {id} not found.");
    }
}
