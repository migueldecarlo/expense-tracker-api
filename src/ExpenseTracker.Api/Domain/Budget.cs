namespace ExpenseTracker.Api.Domain;

/// <summary>Spending limit for one expense category in one month.</summary>
public class Budget
{
    public int Id { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal Limit { get; set; }

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
}
