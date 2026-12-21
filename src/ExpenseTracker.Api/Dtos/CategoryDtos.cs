using System.ComponentModel.DataAnnotations;
using ExpenseTracker.Api.Domain;

namespace ExpenseTracker.Api.Dtos;

public record CategoryResponse(int Id, string Name, TransactionType Type);

public record CategoryRequest(
    [Required, StringLength(50, MinimumLength = 2)] string Name,
    [Required] TransactionType? Type);
