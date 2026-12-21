using System.Data;
using Dapper;
using ExpenseTracker.Api.Data;
using ExpenseTracker.Api.Domain;
using ExpenseTracker.Api.Dtos;
using ExpenseTracker.Api.Errors;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Services;

/// <summary>
/// Ranking of categories in a period. The SQL (CTE + RANK and SUM OVER) lives in the stored
/// procedure dbo.usp_GetCategoryRanking, and Dapper calls it and maps the rows straight to the DTO.
/// It reuses the EF Core connection, so there is only one connection string.
/// </summary>
public class CategoryRankingService(AppDbContext db)
{
    public async Task<CategoryRanking> GetAsync(DateOnly from, DateOnly to, TransactionType type, int top)
    {
        if (from > to)
            throw new BusinessRuleException("'from' must be on or before 'to'.");

        var parameters = new DynamicParameters();
        parameters.Add("From", from.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("To", to.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("Type", type.ToString(), DbType.String, size: 10);
        parameters.Add("Top", top, DbType.Int32);

        var connection = db.Database.GetDbConnection();
        var rows = await connection.QueryAsync<CategoryRankingLine>(
            "dbo.usp_GetCategoryRanking",
            parameters,
            commandType: CommandType.StoredProcedure);

        return new CategoryRanking(from, to, type, rows.AsList());
    }
}
