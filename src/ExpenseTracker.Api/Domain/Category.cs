namespace ExpenseTracker.Api.Domain;

public class Category
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public TransactionType Type { get; set; }

    public List<Transaction> Transactions { get; set; } = [];
    public List<Budget> Budgets { get; set; } = [];
}
