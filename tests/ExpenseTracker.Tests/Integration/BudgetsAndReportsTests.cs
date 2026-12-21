using System.Net;
using System.Net.Http.Json;
using ExpenseTracker.Api.Domain;
using ExpenseTracker.Api.Dtos;

namespace ExpenseTracker.Tests.Integration;

public class BudgetsAndReportsTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Put_budget_creates_then_updates_the_same_month()
    {
        var food = await CreateCategoryAsync("Alimentação", TransactionType.Expense);
        var body = new { categoryId = food.Id, year = 2026, month = 12, limit = 800m };

        var first = await Client.PutAsJsonAsync("/api/budgets", body, Json, Ct);
        var second = await Client.PutAsJsonAsync("/api/budgets", body with { limit = 1000m }, Json, Ct);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var budgets = await Client.GetFromJsonAsync<List<BudgetResponse>>(
            "/api/budgets?year=2026&month=12", Json, Ct);
        Assert.Equal(1000m, Assert.Single(budgets!).Limit);
    }

    [Fact]
    public async Task Put_budget_for_income_category_returns_400()
    {
        var salary = await CreateCategoryAsync("Salário", TransactionType.Income);

        var response = await Client.PutAsJsonAsync("/api/budgets",
            new { categoryId = salary.Id, year = 2026, month = 12, limit = 100m }, Json, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Monthly_report_totals_the_month_and_checks_budgets()
    {
        var salary = await CreateCategoryAsync("Salário", TransactionType.Income);
        var food = await CreateCategoryAsync("Alimentação", TransactionType.Expense);
        var transport = await CreateCategoryAsync("Transporte", TransactionType.Expense);
        var leisure = await CreateCategoryAsync("Lazer", TransactionType.Expense);

        await CreateTransactionAsync(salary.Id, 3000m, new DateOnly(2026, 12, 5));
        await CreateTransactionAsync(food.Id, 500m, new DateOnly(2026, 12, 10));
        await CreateTransactionAsync(food.Id, 350m, new DateOnly(2026, 12, 31));
        await CreateTransactionAsync(transport.Id, 300m, new DateOnly(2026, 12, 15));
        await CreateTransactionAsync(food.Id, 999m, new DateOnly(2027, 1, 1)); // next month, ignored

        await SetBudgetAsync(food.Id, 2026, 12, 1000m);
        await SetBudgetAsync(transport.Id, 2026, 12, 200m);
        await SetBudgetAsync(leisure.Id, 2026, 12, 500m);

        var report = await Client.GetFromJsonAsync<MonthlyReport>(
            "/api/reports/monthly?year=2026&month=12", Json, Ct);

        Assert.Equal(3000m, report!.TotalIncome);
        Assert.Equal(1150m, report.TotalExpenses);
        Assert.Equal(1850m, report.Balance);

        var foodLine = report.Categories.Single(c => c.CategoryId == food.Id);
        Assert.Equal(850m, foodLine.Total);
        Assert.Equal(BudgetStatus.Warning, foodLine.BudgetStatus);

        Assert.Equal(BudgetStatus.Over, report.Categories.Single(c => c.CategoryId == transport.Id).BudgetStatus);
        Assert.Equal(0m, report.Categories.Single(c => c.CategoryId == leisure.Id).Total);
    }

    [Fact]
    public async Task Monthly_report_with_invalid_month_returns_400()
    {
        var response = await Client.GetAsync("/api/reports/monthly?year=2026&month=13", Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Health_endpoint_reports_healthy_database()
    {
        var response = await Client.GetAsync("/health", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(Ct));
    }
}
