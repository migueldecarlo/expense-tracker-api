using ExpenseTracker.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Data;

/// <summary>Adds a few starter categories when the database is empty.</summary>
public static class DataSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Categories.AnyAsync()) return;

        db.Categories.AddRange(
            new Category { Name = "Alimentação", Type = TransactionType.Expense },
            new Category { Name = "Transporte", Type = TransactionType.Expense },
            new Category { Name = "Moradia", Type = TransactionType.Expense },
            new Category { Name = "Lazer", Type = TransactionType.Expense },
            new Category { Name = "Estudos", Type = TransactionType.Expense },
            new Category { Name = "Salário", Type = TransactionType.Income },
            new Category { Name = "Outras receitas", Type = TransactionType.Income });

        await db.SaveChangesAsync();
    }
}
