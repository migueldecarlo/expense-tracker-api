using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ExpenseTracker.Api.Domain;
using ExpenseTracker.Api.Dtos;

namespace ExpenseTracker.Tests.Integration;

[Collection(ApiCollection.Name)]
public abstract class IntegrationTestBase(ApiFactory factory) : IAsyncLifetime
{
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected HttpClient Client { get; } = factory.CreateClient();

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync()
    {
        Client.Dispose();
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

    protected async Task<CategoryResponse> CreateCategoryAsync(string name, TransactionType type)
    {
        var response = await Client.PostAsJsonAsync("/api/categories", new { name, type }, Json);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CategoryResponse>(Json))!;
    }

    protected async Task<TransactionResponse> CreateTransactionAsync(
        int categoryId, decimal amount, DateOnly date, string description = "Test")
    {
        var response = await Client.PostAsJsonAsync("/api/transactions",
            new { description, amount, date, categoryId }, Json);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TransactionResponse>(Json))!;
    }

    protected async Task SetBudgetAsync(int categoryId, int year, int month, decimal limit)
    {
        var response = await Client.PutAsJsonAsync("/api/budgets",
            new { categoryId, year, month, limit }, Json);
        response.EnsureSuccessStatusCode();
    }

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;
}
