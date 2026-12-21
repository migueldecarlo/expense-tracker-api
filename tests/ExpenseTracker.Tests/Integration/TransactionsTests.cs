using System.Net;
using System.Net.Http.Json;
using ExpenseTracker.Api.Domain;
using ExpenseTracker.Api.Dtos;

namespace ExpenseTracker.Tests.Integration;

public class TransactionsTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Post_takes_the_type_from_the_category()
    {
        var salary = await CreateCategoryAsync("Salário", TransactionType.Income);

        var created = await CreateTransactionAsync(salary.Id, 1500m, new DateOnly(2026, 12, 5), "Bolsa do estágio");

        Assert.Equal(TransactionType.Income, created.Type);
        Assert.Equal("Salário", created.CategoryName);
        Assert.Equal(1500m, created.Amount);
    }

    [Fact]
    public async Task Post_with_unknown_category_returns_400()
    {
        var response = await Client.PostAsJsonAsync("/api/transactions",
            new { description = "Almoço", amount = 25m, date = "2026-12-01", categoryId = 999 }, Json, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public async Task Post_with_zero_or_negative_amount_returns_400(decimal amount)
    {
        var food = await CreateCategoryAsync("Alimentação", TransactionType.Expense);

        var response = await Client.PostAsJsonAsync("/api/transactions",
            new { description = "Almoço", amount, date = "2026-12-01", categoryId = food.Id }, Json, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task List_filters_by_date_range_and_pages_results_newest_first()
    {
        var food = await CreateCategoryAsync("Alimentação", TransactionType.Expense);
        await CreateTransactionAsync(food.Id, 10m, new DateOnly(2026, 11, 30), "Fora do filtro");
        await CreateTransactionAsync(food.Id, 20m, new DateOnly(2026, 12, 1), "Dia 1");
        await CreateTransactionAsync(food.Id, 30m, new DateOnly(2026, 12, 2), "Dia 2");
        await CreateTransactionAsync(food.Id, 40m, new DateOnly(2026, 12, 3), "Dia 3");

        var page = await Client.GetFromJsonAsync<PagedResponse<TransactionResponse>>(
            "/api/transactions?from=2026-12-01&to=2026-12-31&page=1&pageSize=2", Json, Ct);

        Assert.Equal(3, page!.TotalCount);
        Assert.Equal(["Dia 3", "Dia 2"], page.Items.Select(t => t.Description));
    }

    [Fact]
    public async Task List_with_from_after_to_returns_400()
    {
        var response = await Client.GetAsync("/api/transactions?from=2026-12-31&to=2026-12-01", Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Put_updates_and_Delete_removes_the_transaction()
    {
        var food = await CreateCategoryAsync("Alimentação", TransactionType.Expense);
        var created = await CreateTransactionAsync(food.Id, 25m, new DateOnly(2026, 12, 1), "Almoço");

        var put = await Client.PutAsJsonAsync($"/api/transactions/{created.Id}",
            new { description = "Almoço e café", amount = 32.5m, date = "2026-12-01", categoryId = food.Id }, Json, Ct);
        var updated = await put.Content.ReadFromJsonAsync<TransactionResponse>(Json, Ct);
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal(32.5m, updated!.Amount);

        var delete = await Client.DeleteAsync($"/api/transactions/{created.Id}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var get = await Client.GetAsync($"/api/transactions/{created.Id}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }
}
