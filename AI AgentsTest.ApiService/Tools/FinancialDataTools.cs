using AI_AgentsTest.ApiService.Services;
using System.ComponentModel;
using System.Text.Json;

namespace AI_AgentsTest.ApiService.Tools;

/// <summary>
/// Financial data analysis tools for agents - Microsoft.Extensions.AI compatible
/// </summary>
public class FinancialDataTools
{
    private readonly TransactionService _transactionService;

    public FinancialDataTools(TransactionService transactionService)
    {
        _transactionService = transactionService;
    }

    [Description("Get all transactions for a specific category within an optional date range")]
    public string GetTransactionsByCategory(
        [Description("The spending category (e.g., 'coffee', 'groceries', 'restaurants', 'delivery', 'subscriptions')")] string category,
        [Description("Start date in ISO format (optional)")] string? startDate = null,
        [Description("End date in ISO format (optional)")] string? endDate = null)
    {
        DateTime? start = string.IsNullOrEmpty(startDate) ? null : DateTime.Parse(startDate);
        DateTime? end = string.IsNullOrEmpty(endDate) ? null : DateTime.Parse(endDate);

        var transactions = _transactionService.GetTransactionsByCategory(category, start, end);
        var totalSpent = Math.Abs(transactions.Sum(t => t.Amount));
        var count = transactions.Count;

        return JsonSerializer.Serialize(new
        {
            Category = category,
            TransactionCount = count,
            TotalSpent = totalSpent,
            Currency = "USD",
            Transactions = transactions.Take(10).Select(t => new
            {
                Date = t.Date.ToString("yyyy-MM-dd HH:mm"),
                Merchant = t.Merchant,
                Amount = Math.Abs(t.Amount)
            })
        });
    }

    [Description("Get all transactions within a specific date range, optionally filtered by category")]
    public string GetTransactionsByDateRange(
        [Description("Start date in ISO format (e.g., '2024-01-01')")] string startDate,
        [Description("End date in ISO format (e.g., '2024-12-31')")] string endDate,
        [Description("Filter by category (optional)")] string? category = null)
    {
        var start = DateTime.Parse(startDate);
        var end = DateTime.Parse(endDate);

        var transactions = _transactionService.GetTransactionsByDateRange(start, end, category);
        var totalSpent = Math.Abs(transactions.Where(t => t.Amount < 0).Sum(t => t.Amount));
        var totalIncome = transactions.Where(t => t.Amount > 0).Sum(t => t.Amount);

        return JsonSerializer.Serialize(new
        {
            StartDate = startDate,
            EndDate = endDate,
            Category = category,
            TransactionCount = transactions.Count,
            TotalSpent = totalSpent,
            TotalIncome = totalIncome,
            NetBalance = totalIncome - totalSpent,
            Transactions = transactions.Take(20).Select(t => new
            {
                Date = t.Date.ToString("yyyy-MM-dd HH:mm"),
                Merchant = t.Merchant,
                Amount = t.Amount,
                Category = t.Category
            })
        });
    }

    [Description("Get the top merchants by spending amount, ranked from highest to lowest")]
    public string GetTopMerchants(
        [Description("Number of top merchants to return (default: 5)")] int topN = 5,
        [Description("Start date in ISO format (optional)")] string? startDate = null,
        [Description("End date in ISO format (optional)")] string? endDate = null)
    {
        DateTime? start = string.IsNullOrEmpty(startDate) ? null : DateTime.Parse(startDate);
        DateTime? end = string.IsNullOrEmpty(endDate) ? null : DateTime.Parse(endDate);

        var topMerchants = _transactionService.GetTopMerchants(topN, start, end);

        return JsonSerializer.Serialize(new
        {
            TopMerchants = topMerchants.Select(m => new
            {
                Merchant = m.Merchant,
                Category = m.Category,
                TotalSpent = m.TotalSpent,
                TransactionCount = m.TransactionCount
            })
        });
    }

    [Description("Get all recurring transactions (subscriptions) within an optional date range")]
    public string GetRecurringTransactions(
        [Description("Start date in ISO format (optional)")] string? startDate = null,
        [Description("End date in ISO format (optional)")] string? endDate = null)
    {
        DateTime? start = string.IsNullOrEmpty(startDate) ? null : DateTime.Parse(startDate);
        DateTime? end = string.IsNullOrEmpty(endDate) ? null : DateTime.Parse(endDate);

        var subscriptions = _transactionService.GetRecurringTransactions(start, end);
        var totalCost = Math.Abs(subscriptions.Sum(t => t.Amount));

        var groupedByMerchant = subscriptions
            .GroupBy(s => s.Merchant)
            .Select(g => new
            {
                Merchant = g.Key,
                LastPayment = g.Max(t => t.Date).ToString("yyyy-MM-dd"),
                MonthlyAmount = Math.Abs(g.Average(t => t.Amount)),
                PaymentCount = g.Count()
            });

        return JsonSerializer.Serialize(new
        {
            TotalMonthlySubscriptionCost = totalCost,
            SubscriptionCount = groupedByMerchant.Count(),
            Subscriptions = groupedByMerchant
        });
    }

    [Description("Get comprehensive financial summary including income, expenses, and category breakdown")]
    public string GetSummaryStatistics(
        [Description("Start date in ISO format (optional)")] string? startDate = null,
        [Description("End date in ISO format (optional)")] string? endDate = null)
    {
        DateTime? start = string.IsNullOrEmpty(startDate) ? null : DateTime.Parse(startDate);
        DateTime? end = string.IsNullOrEmpty(endDate) ? null : DateTime.Parse(endDate);

        var (totalIncome, totalExpenses, netBalance, categoryBreakdown) = 
            _transactionService.GetSummaryStatistics(start, end);

        return JsonSerializer.Serialize(new
        {
            TotalIncome = totalIncome,
            TotalExpenses = totalExpenses,
            NetBalance = netBalance,
            CategoryBreakdown = categoryBreakdown.OrderByDescending(c => c.Value).ToDictionary(c => c.Key, c => c.Value)
        });
    }

    [Description("Analyze spending patterns by time of day for a specific category (useful for identifying late-night orders)")]
    public string GetSpendingByTimeOfDay(
        [Description("The spending category to analyze (e.g., 'delivery')")] string category,
        [Description("Start date in ISO format (optional)")] string? startDate = null,
        [Description("End date in ISO format (optional)")] string? endDate = null)
    {
        DateTime? start = string.IsNullOrEmpty(startDate) ? null : DateTime.Parse(startDate);
        DateTime? end = string.IsNullOrEmpty(endDate) ? null : DateTime.Parse(endDate);

        var byTimeOfDay = _transactionService.GetTransactionsByTimeOfDay(category, start, end);

        var beforeNine = byTimeOfDay.GetValueOrDefault("BeforeNine", new List<Models.Transaction>());
        var afterNine = byTimeOfDay.GetValueOrDefault("AfterNine", new List<Models.Transaction>());

        return JsonSerializer.Serialize(new
        {
            Category = category,
            BeforeNinePM = new
            {
                Count = beforeNine.Count,
                TotalSpent = Math.Abs(beforeNine.Sum(t => t.Amount)),
                AverageAmount = beforeNine.Any() ? Math.Abs(beforeNine.Average(t => t.Amount)) : 0
            },
            AfterNinePM = new
            {
                Count = afterNine.Count,
                TotalSpent = Math.Abs(afterNine.Sum(t => t.Amount)),
                AverageAmount = afterNine.Any() ? Math.Abs(afterNine.Average(t => t.Amount)) : 0
            },
            LateNightPercentage = afterNine.Count + beforeNine.Count > 0 
                ? (double)afterNine.Count / (afterNine.Count + beforeNine.Count) * 100 
                : 0
        });
    }

    [Description("Compare spending between two time periods to identify trends and changes")]
    public string ComparePeriods(
        [Description("Period 1 start date in ISO format")] string period1Start,
        [Description("Period 1 end date in ISO format")] string period1End,
        [Description("Period 2 start date in ISO format")] string period2Start,
        [Description("Period 2 end date in ISO format")] string period2End,
        [Description("Filter by category (optional)")] string? category = null)
    {
        var p1Start = DateTime.Parse(period1Start);
        var p1End = DateTime.Parse(period1End);
        var p2Start = DateTime.Parse(period2Start);
        var p2End = DateTime.Parse(period2End);

        var (period1Total, period2Total, change, changePercent) = 
            _transactionService.ComparePeriodsSpending(p1Start, p1End, p2Start, p2End, category);

        return JsonSerializer.Serialize(new
        {
            Period1 = new { StartDate = period1Start, EndDate = period1End, TotalSpent = period1Total },
            Period2 = new { StartDate = period2Start, EndDate = period2End, TotalSpent = period2Total },
            Change = change,
            ChangePercent = changePercent,
            Category = category,
            Trend = change > 0 ? "Increase" : change < 0 ? "Decrease" : "Stable"
        });
    }

    [Description("Get average spending by day of week to identify weekend vs weekday patterns")]
    public string GetAverageSpendingByDayOfWeek(
        [Description("Start date in ISO format (optional)")] string? startDate = null,
        [Description("End date in ISO format (optional)")] string? endDate = null)
    {
        DateTime? start = string.IsNullOrEmpty(startDate) ? null : DateTime.Parse(startDate);
        DateTime? end = string.IsNullOrEmpty(endDate) ? null : DateTime.Parse(endDate);

        var byDayOfWeek = _transactionService.GetAverageSpendingByDayOfWeek(start, end);

        return JsonSerializer.Serialize(new
        {
            AverageByDay = byDayOfWeek
        });
    }

    [Description("Detect potentially suspicious or fraudulent transactions based on unusual patterns")]
    public string DetectSuspiciousTransactions()
    {
        var suspicious = _transactionService.DetectSuspiciousTransactions();

        return JsonSerializer.Serialize(new
        {
            SuspiciousCount = suspicious.Count,
            Transactions = suspicious.Select(t => new
            {
                Date = t.Date.ToString("yyyy-MM-dd HH:mm"),
                Merchant = t.Merchant,
                Amount = Math.Abs(t.Amount),
                Category = t.Category,
                Account = t.Account
            })
        });
    }
}
