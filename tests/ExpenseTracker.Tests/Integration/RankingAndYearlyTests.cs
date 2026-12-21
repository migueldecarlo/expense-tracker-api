using System.Net;
using System.Net.Http.Json;
using ExpenseTracker.Api.Domain;
using ExpenseTracker.Api.Dtos;

namespace ExpenseTracker.Tests.Integration;

/// <summary>
/// Ranking: stored procedure dbo.usp_GetCategoryRanking (created by migration) called with Dapper.
/// Yearly: LINQ query with GroupBy and filters, translated by EF Core.
/// </summary>
public class RankingAndYearlyTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Ranking_orders_categories_by_total_with_share_count_and_average()
    {
        var food = await CreateCategoryAsync("Alimentação", TransactionType.Expense);
        var transport = await CreateCategoryAsync("Transporte", TransactionType.Expense);
        var leisure = await CreateCategoryAsync("Lazer", TransactionType.Expense);

        await CreateTransactionAsync(food.Id, 400m, new DateOnly(2026, 12, 2));
        await CreateTransactionAsync(food.Id, 200m, new DateOnly(2026, 12, 9));
        await CreateTransactionAsync(transport.Id, 300m, new DateOnly(2026, 12, 3));
        await CreateTransactionAsync(leisure.Id, 100m, new DateOnly(2026, 12, 4));

        var ranking = await Client.GetFromJsonAsync<CategoryRanking>(
            "/api/reports/ranking?from=2026-12-01&to=2026-12-31", Json, Ct);

        Assert.Equal(["Alimentação", "Transporte", "Lazer"], ranking!.Categories.Select(c => c.CategoryName));
        Assert.Equal([1, 2, 3], ranking.Categories.Select(c => c.Position));

        var first = ranking.Categories[0];
        Assert.Equal(600m, first.Total);
        Assert.Equal(2, first.TransactionCount);
        Assert.Equal(300m, first.AverageAmount);
        Assert.Equal(60.0m, first.PercentOfTotal); // 600 of 1000
    }

    [Fact]
    public async Task Ranking_respects_period_type_and_top()
    {
        var food = await CreateCategoryAsync("Alimentação", TransactionType.Expense);
        var transport = await CreateCategoryAsync("Transporte", TransactionType.Expense);
        var salary = await CreateCategoryAsync("Salário", TransactionType.Income);

        await CreateTransactionAsync(food.Id, 50m, new DateOnly(2026, 12, 10));
        await CreateTransactionAsync(transport.Id, 80m, new DateOnly(2026, 12, 11));
        await CreateTransactionAsync(food.Id, 999m, new DateOnly(2026, 11, 30)); // outside the period
        await CreateTransactionAsync(salary.Id, 3000m, new DateOnly(2026, 12, 5)); // income

        var top1 = await Client.GetFromJsonAsync<CategoryRanking>(
            "/api/reports/ranking?from=2026-12-01&to=2026-12-31&type=Expense&top=1", Json, Ct);
        var line = Assert.Single(top1!.Categories);
        Assert.Equal("Transporte", line.CategoryName);
        // The share is over all categories of the period, not only the ones returned.
        Assert.Equal(61.5m, line.PercentOfTotal); // 80 of 130

        var income = await Client.GetFromJsonAsync<CategoryRanking>(
            "/api/reports/ranking?from=2026-12-01&to=2026-12-31&type=Income", Json, Ct);
        Assert.Equal("Salário", Assert.Single(income!.Categories).CategoryName);
    }

    [Fact]
    public async Task Ranking_of_empty_period_returns_empty_list()
    {
        var ranking = await Client.GetFromJsonAsync<CategoryRanking>(
            "/api/reports/ranking?from=2020-01-01&to=2020-01-31", Json, Ct);

        Assert.Empty(ranking!.Categories);
    }

    [Theory]
    [InlineData("/api/reports/ranking?from=2026-12-31&to=2026-12-01")]
    [InlineData("/api/reports/ranking?to=2026-12-31")]
    [InlineData("/api/reports/ranking?from=2026-12-01&to=2026-12-31&top=0")]
    public async Task Ranking_with_invalid_query_returns_400(string url)
    {
        var response = await Client.GetAsync(url, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Yearly_groups_by_month_and_fills_months_without_data()
    {
        var food = await CreateCategoryAsync("Alimentação", TransactionType.Expense);
        var salary = await CreateCategoryAsync("Salário", TransactionType.Income);

        await CreateTransactionAsync(salary.Id, 1500m, new DateOnly(2026, 3, 5));
        await CreateTransactionAsync(food.Id, 200m, new DateOnly(2026, 3, 10));
        await CreateTransactionAsync(food.Id, 100m, new DateOnly(2026, 3, 31));
        await CreateTransactionAsync(food.Id, 700m, new DateOnly(2026, 12, 1));
        await CreateTransactionAsync(food.Id, 999m, new DateOnly(2025, 12, 31)); // other year

        var summary = await Client.GetFromJsonAsync<YearlySummary>(
            "/api/reports/yearly?year=2026", Json, Ct);

        Assert.Equal(12, summary!.Months.Count);
        Assert.Equal(new MonthSummary(3, 1500m, 300m, 1200m), summary.Months[2]);
        Assert.Equal(new MonthSummary(12, 0m, 700m, -700m), summary.Months[11]);
        Assert.Equal(new MonthSummary(1, 0m, 0m, 0m), summary.Months[0]);
        Assert.Equal(1500m, summary.TotalIncome);
        Assert.Equal(1000m, summary.TotalExpenses);
        Assert.Equal(500m, summary.Balance);
    }

    [Fact]
    public async Task Yearly_can_filter_by_category()
    {
        var food = await CreateCategoryAsync("Alimentação", TransactionType.Expense);
        var transport = await CreateCategoryAsync("Transporte", TransactionType.Expense);
        await CreateTransactionAsync(food.Id, 200m, new DateOnly(2026, 5, 10));
        await CreateTransactionAsync(transport.Id, 90m, new DateOnly(2026, 5, 11));

        var summary = await Client.GetFromJsonAsync<YearlySummary>(
            $"/api/reports/yearly?year=2026&categoryId={transport.Id}", Json, Ct);

        Assert.Equal(transport.Id, summary!.CategoryId);
        Assert.Equal(90m, summary.TotalExpenses);
        Assert.Equal(90m, summary.Months[4].Expenses);
    }
}
