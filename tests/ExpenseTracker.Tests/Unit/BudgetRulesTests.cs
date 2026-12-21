using ExpenseTracker.Api.Domain;

namespace ExpenseTracker.Tests.Unit;

public class BudgetRulesTests
{
    [Theory]
    [InlineData(0, 100, BudgetStatus.Ok)]
    [InlineData(79.99, 100, BudgetStatus.Ok)]
    [InlineData(80, 100, BudgetStatus.Warning)]
    [InlineData(100, 100, BudgetStatus.Warning)]
    [InlineData(100.01, 100, BudgetStatus.Over)]
    public void GetStatus_uses_80_percent_as_warning_and_above_limit_as_over(
        decimal spent, decimal limit, BudgetStatus expected)
    {
        Assert.Equal(expected, BudgetRules.GetStatus(spent, limit));
    }

    [Fact]
    public void GetStatus_without_limit_is_NoBudget()
    {
        Assert.Equal(BudgetStatus.NoBudget, BudgetRules.GetStatus(500m, null));
    }

    [Theory]
    [InlineData(850, 1000, 85.0)]
    [InlineData(1, 3, 33.3)]
    [InlineData(300, 200, 150.0)]
    public void GetPercentUsed_rounds_to_one_decimal(decimal spent, decimal limit, decimal expected)
    {
        Assert.Equal(expected, BudgetRules.GetPercentUsed(spent, limit));
    }

    [Fact]
    public void GetPercentUsed_without_limit_is_null()
    {
        Assert.Null(BudgetRules.GetPercentUsed(10m, null));
    }
}
