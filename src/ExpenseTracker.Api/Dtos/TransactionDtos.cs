using System.ComponentModel.DataAnnotations;
using ExpenseTracker.Api.Domain;

namespace ExpenseTracker.Api.Dtos;

public record TransactionResponse(
    int Id,
    string Description,
    decimal Amount,
    DateOnly Date,
    TransactionType Type,
    int CategoryId,
    string CategoryName);

public record TransactionRequest(
    [Required, StringLength(200, MinimumLength = 2)] string Description,
    [Range(0.01, 1_000_000_000)] decimal Amount,
    [Required] DateOnly? Date,
    [Range(1, int.MaxValue)] int CategoryId);

public record TransactionFilter(
    DateOnly? From = null,
    DateOnly? To = null,
    int? CategoryId = null,
    TransactionType? Type = null,
    [Range(1, int.MaxValue)] int Page = 1,
    [Range(1, 100)] int PageSize = 20);

public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
