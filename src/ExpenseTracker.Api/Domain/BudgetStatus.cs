namespace ExpenseTracker.Api.Domain;

public enum BudgetStatus
{
    NoBudget,
    Ok,
    Warning,
    Over
}

public static class BudgetRules
{
    /// <summary>From 80% of the limit on, the category gets a warning.</summary>
    public const decimal WarningThreshold = 0.8m;

    public static BudgetStatus GetStatus(decimal spent, decimal? limit)
    {
        if (limit is null) return BudgetStatus.NoBudget;
        if (spent > limit) return BudgetStatus.Over;
        if (spent >= limit * WarningThreshold) return BudgetStatus.Warning;
        return BudgetStatus.Ok;
    }

    public static decimal? GetPercentUsed(decimal spent, decimal? limit)
    {
        if (limit is null or 0) return null;
        return Math.Round(spent / limit.Value * 100, 1);
    }
}
