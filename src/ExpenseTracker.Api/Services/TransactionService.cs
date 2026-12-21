using ExpenseTracker.Api.Data;
using ExpenseTracker.Api.Domain;
using ExpenseTracker.Api.Dtos;
using ExpenseTracker.Api.Errors;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Services;

public class TransactionService(AppDbContext db, TimeProvider clock)
{
    public async Task<PagedResponse<TransactionResponse>> ListAsync(TransactionFilter filter)
    {
        if (filter.From > filter.To)
            throw new BusinessRuleException("'from' must be on or before 'to'.");

        var query = db.Transactions.AsNoTracking();
        if (filter.From is not null) query = query.Where(t => t.Date >= filter.From);
        if (filter.To is not null) query = query.Where(t => t.Date <= filter.To);
        if (filter.CategoryId is not null) query = query.Where(t => t.CategoryId == filter.CategoryId);
        if (filter.Type is not null) query = query.Where(t => t.Type == filter.Type);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(t => t.Date).ThenByDescending(t => t.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(t => new TransactionResponse(
                t.Id, t.Description, t.Amount, t.Date, t.Type, t.CategoryId, t.Category.Name))
            .ToListAsync();

        return new PagedResponse<TransactionResponse>(items, filter.Page, filter.PageSize, total);
    }

    public async Task<TransactionResponse> GetAsync(int id)
    {
        var transaction = await db.Transactions.AsNoTracking()
            .Include(t => t.Category)
            .FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new NotFoundException($"Transaction {id} not found.");
        return ToResponse(transaction);
    }

    public async Task<TransactionResponse> CreateAsync(TransactionRequest request)
    {
        var category = await FindCategoryAsync(request.CategoryId);

        var transaction = new Transaction
        {
            Description = request.Description.Trim(),
            Amount = request.Amount,
            Date = request.Date!.Value,
            // The type always comes from the category, so the two never disagree.
            Type = category.Type,
            CategoryId = category.Id,
            Category = category,
            CreatedAt = clock.GetUtcNow().UtcDateTime
        };

        db.Transactions.Add(transaction);
        await db.SaveChangesAsync();
        return ToResponse(transaction);
    }

    public async Task<TransactionResponse> UpdateAsync(int id, TransactionRequest request)
    {
        var transaction = await db.Transactions.FindAsync(id)
            ?? throw new NotFoundException($"Transaction {id} not found.");
        var category = await FindCategoryAsync(request.CategoryId);

        transaction.Description = request.Description.Trim();
        transaction.Amount = request.Amount;
        transaction.Date = request.Date!.Value;
        transaction.CategoryId = category.Id;
        transaction.Category = category;
        transaction.Type = category.Type;

        await db.SaveChangesAsync();
        return ToResponse(transaction);
    }

    public async Task DeleteAsync(int id)
    {
        var deleted = await db.Transactions.Where(t => t.Id == id).ExecuteDeleteAsync();
        if (deleted == 0) throw new NotFoundException($"Transaction {id} not found.");
    }

    private async Task<Category> FindCategoryAsync(int id) =>
        await db.Categories.FindAsync(id)
        ?? throw new BusinessRuleException($"Category {id} does not exist.");

    private static TransactionResponse ToResponse(Transaction t) =>
        new(t.Id, t.Description, t.Amount, t.Date, t.Type, t.CategoryId, t.Category.Name);
}
