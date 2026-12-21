using System.Net;
using System.Net.Http.Json;
using ExpenseTracker.Api.Domain;
using ExpenseTracker.Api.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Tests.Integration;

public class CategoriesTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Post_creates_category_and_returns_201_with_location()
    {
        var response = await Client.PostAsJsonAsync("/api/categories",
            new { name = "Mercado", type = "Expense" }, Json, Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CategoryResponse>(Json, Ct);
        Assert.Equal("Mercado", created!.Name);
        Assert.Equal(TransactionType.Expense, created.Type);
        Assert.EndsWith($"/api/categories/{created.Id}", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Post_with_duplicate_name_returns_409()
    {
        await CreateCategoryAsync("Mercado", TransactionType.Expense);

        var response = await Client.PostAsJsonAsync("/api/categories",
            new { name = "Mercado", type = "Expense" }, Json, Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Post_with_invalid_body_returns_400_with_field_errors()
    {
        var response = await Client.PostAsJsonAsync("/api/categories", new { name = "x" }, Json, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json, Ct);
        Assert.Contains("Name", problem!.Errors.Keys);
        Assert.Contains("Type", problem.Errors.Keys);
    }

    [Fact]
    public async Task Get_unknown_id_returns_404_problem_details()
    {
        var response = await Client.GetAsync("/api/categories/999", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task List_can_filter_by_type()
    {
        await CreateCategoryAsync("Mercado", TransactionType.Expense);
        await CreateCategoryAsync("Salário", TransactionType.Income);

        var income = await Client.GetFromJsonAsync<List<CategoryResponse>>(
            "/api/categories?type=Income", Json, Ct);

        var only = Assert.Single(income!);
        Assert.Equal("Salário", only.Name);
    }

    [Fact]
    public async Task Delete_category_with_transactions_returns_409()
    {
        var category = await CreateCategoryAsync("Mercado", TransactionType.Expense);
        await CreateTransactionAsync(category.Id, 50m, new DateOnly(2026, 12, 1));

        var response = await Client.DeleteAsync($"/api/categories/{category.Id}", Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Delete_empty_category_returns_204()
    {
        var category = await CreateCategoryAsync("Mercado", TransactionType.Expense);

        var response = await Client.DeleteAsync($"/api/categories/{category.Id}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var after = await Client.GetAsync($"/api/categories/{category.Id}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, after.StatusCode);
    }
}
