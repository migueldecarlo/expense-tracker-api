using ExpenseTracker.Api.Domain;
using ExpenseTracker.Api.Services;

namespace ExpenseTracker.Tests.Unit;

public class MonthlyReportBuilderTests
{
    [Fact]
    public void Sums_income_and_expenses_and_computes_balance()
    {
        var totals = new[]
        {
            new CategoryTotal(1, "Salário", TransactionType.Income, 3000m),
            new CategoryTotal(2, "Alimentação", TransactionType.Expense, 850m),
            new CategoryTotal(3, "Transporte", TransactionType.Expense, 300m),
        };

        var report = MonthlyReportBuilder.Build(2026, 12, totals, []);

        Assert.Equal(3000m, report.TotalIncome);
        Assert.Equal(1150m, report.TotalExpenses);
        Assert.Equal(1850m, report.Balance);
    }

    [Fact]
    public void Compares_each_expense_category_with_its_budget()
    {
        var totals = new[]
        {
            new CategoryTotal(2, "Alimentação", TransactionType.Expense, 850m),
            new CategoryTotal(3, "Transporte", TransactionType.Expense, 300m),
        };
        var budgets = new[]
        {
            new CategoryBudget(2, "Alimentação", 1000m),
            new CategoryBudget(3, "Transporte", 200m),
        };

        var report = MonthlyReportBuilder.Build(2026, 12, totals, budgets);

        var food = report.Categories.Single(c => c.CategoryId == 2);
        Assert.Equal(85.0m, food.PercentUsed);
        Assert.Equal(BudgetStatus.Warning, food.BudgetStatus);

        var transport = report.Categories.Single(c => c.CategoryId == 3);
        Assert.Equal(BudgetStatus.Over, transport.BudgetStatus);
    }

    [Fact]
    public void Shows_budgeted_category_with_no_spending_at_zero()
    {
        var budgets = new[] { new CategoryBudget(4, "Lazer", 500m) };

        var report = MonthlyReportBuilder.Build(2026, 12, [], budgets);

        var leisure = Assert.Single(report.Categories);
        Assert.Equal(0m, leisure.Total);
        Assert.Equal(0m, leisure.PercentUsed);
        Assert.Equal(BudgetStatus.Ok, leisure.BudgetStatus);
    }

    [Fact]
    public void Income_categories_never_have_a_budget_status()
    {
        var totals = new[] { new CategoryTotal(1, "Salário", TransactionType.Income, 3000m) };

        var report = MonthlyReportBuilder.Build(2026, 12, totals, []);

        var salary = Assert.Single(report.Categories);
        Assert.Equal(BudgetStatus.NoBudget, salary.BudgetStatus);
        Assert.Null(salary.BudgetLimit);
    }

    [Fact]
    public void Empty_month_returns_zeros()
    {
        var report = MonthlyReportBuilder.Build(2026, 1, [], []);

        Assert.Equal(0m, report.Balance);
        Assert.Empty(report.Categories);
    }
}
