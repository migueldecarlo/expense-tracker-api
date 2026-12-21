using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExpenseTracker.Api.Data.Migrations
{
    /// <summary>Creates the stored procedure behind GET /api/reports/ranking (called with Dapper).</summary>
    public partial class AddCategoryRankingProcedure : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE OR ALTER PROCEDURE dbo.usp_GetCategoryRanking
                    @From date,
                    @To date,
                    @Type nvarchar(10),
                    @Top int
                AS
                BEGIN
                    SET NOCOUNT ON;

                    WITH Totals AS (
                        SELECT c.Id AS CategoryId,
                               c.Name AS CategoryName,
                               SUM(t.Amount) AS Total,
                               COUNT(*) AS TransactionCount
                        FROM dbo.Transactions t
                        INNER JOIN dbo.Categories c ON c.Id = t.CategoryId
                        WHERE t.[Date] >= @From
                          AND t.[Date] <= @To
                          AND t.[Type] = @Type
                        GROUP BY c.Id, c.Name
                    )
                    -- The window functions run before TOP, so the % is over all categories.
                    SELECT TOP (@Top)
                        CAST(RANK() OVER (ORDER BY Total DESC) AS int) AS Position,
                        CategoryId,
                        CategoryName,
                        CAST(Total AS decimal(18, 2)) AS Total,
                        TransactionCount,
                        CAST(ROUND(Total * 100.0 / SUM(Total) OVER (), 1) AS decimal(5, 1)) AS PercentOfTotal,
                        CAST(ROUND(Total / TransactionCount, 2) AS decimal(18, 2)) AS AverageAmount
                    FROM Totals
                    ORDER BY Total DESC, CategoryName;
                END
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.usp_GetCategoryRanking;");
        }
    }
}
