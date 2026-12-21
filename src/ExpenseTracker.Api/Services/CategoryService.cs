using ExpenseTracker.Api.Data;
using ExpenseTracker.Api.Domain;
using ExpenseTracker.Api.Dtos;
using ExpenseTracker.Api.Errors;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Services;

public class CategoryService(AppDbContext db)
{
    public async Task<List<CategoryResponse>> ListAsync(TransactionType? type)
    {
        var query = db.Categories.AsNoTracking();
        if (type is not null) query = query.Where(c => c.Type == type);

        return await query
            .OrderBy(c => c.Name)
            .Select(c => new CategoryResponse(c.Id, c.Name, c.Type))
            .ToListAsync();
    }

    public async Task<CategoryResponse> GetAsync(int id)
    {
        var category = await FindAsync(id);
        return ToResponse(category);
    }

    public async Task<CategoryResponse> CreateAsync(CategoryRequest request)
    {
        var name = request.Name.Trim();
        await EnsureNameIsFreeAsync(name, ignoreId: null);

        var category = new Category { Name = name, Type = request.Type!.Value };
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        return ToResponse(category);
    }

    public async Task<CategoryResponse> UpdateAsync(int id, CategoryRequest request)
    {
        var category = await FindAsync(id);
        var name = request.Name.Trim();
        await EnsureNameIsFreeAsync(name, ignoreId: id);

        var newType = request.Type!.Value;
        if (newType != category.Type && await db.Transactions.AnyAsync(t => t.CategoryId == id))
            throw new BusinessRuleException("Cannot change the type of a category that already has transactions.");

        category.Name = name;
        category.Type = newType;
        await db.SaveChangesAsync();
        return ToResponse(category);
    }

    public async Task DeleteAsync(int id)
    {
        var category = await FindAsync(id);
        if (await db.Transactions.AnyAsync(t => t.CategoryId == id))
            throw new ConflictException("This category has transactions. Delete or move them first.");

        db.Categories.Remove(category);
        await db.SaveChangesAsync();
    }

    private async Task<Category> FindAsync(int id) =>
        await db.Categories.FindAsync(id)
        ?? throw new NotFoundException($"Category {id} not found.");

    private async Task EnsureNameIsFreeAsync(string name, int? ignoreId)
    {
        var taken = await db.Categories.AnyAsync(c => c.Name == name && c.Id != ignoreId);
        if (taken) throw new ConflictException($"A category named '{name}' already exists.");
    }

    private static CategoryResponse ToResponse(Category c) => new(c.Id, c.Name, c.Type);
}
