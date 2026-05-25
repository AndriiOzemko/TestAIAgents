using AI_AgentsTest.ApiService.Models;
using CsvHelper;
using CsvHelper.Configuration;
using System.Globalization;

namespace AI_AgentsTest.ApiService.Services;

/// <summary>
/// Service for loading and querying financial transaction data from CSV
/// </summary>
public class TransactionService
{
    private readonly List<Transaction> _transactions = new();
    private readonly ILogger<TransactionService> _logger;

    public TransactionService(ILogger<TransactionService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Load transactions from CSV file on startup
    /// </summary>
    public async Task LoadTransactionsAsync(string csvFilePath)
    {
        try
        {
            if (!File.Exists(csvFilePath))
            {
                _logger.LogWarning("CSV file not found at {Path}. Using empty transaction list.", csvFilePath);
                return;
            }

            using var reader = new StreamReader(csvFilePath);
            using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = true,
                TrimOptions = TrimOptions.Trim
            });

            csv.Context.RegisterClassMap<TransactionMap>();
            var records = csv.GetRecords<Transaction>().ToList();
            _transactions.AddRange(records);

            _logger.LogInformation("Loaded {Count} transactions from CSV", _transactions.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading transactions from {Path}", csvFilePath);
            throw;
        }
    }

    /// <summary>
    /// Get all transactions
    /// </summary>
    public IReadOnlyList<Transaction> GetAllTransactions() => _transactions.AsReadOnly();

    /// <summary>
    /// Get transactions by category
    /// </summary>
    public List<Transaction> GetTransactionsByCategory(string category, DateTime? startDate = null, DateTime? endDate = null)
    {
        var query = _transactions.Where(t => t.Category.Equals(category, StringComparison.OrdinalIgnoreCase));

        if (startDate.HasValue)
            query = query.Where(t => t.Date >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(t => t.Date <= endDate.Value);

        return query.OrderByDescending(t => t.Date).ToList();
    }

    /// <summary>
    /// Get transactions within a date range
    /// </summary>
    public List<Transaction> GetTransactionsByDateRange(DateTime startDate, DateTime endDate, string? category = null)
    {
        var query = _transactions.Where(t => t.Date >= startDate && t.Date <= endDate);

        if (!string.IsNullOrEmpty(category))
            query = query.Where(t => t.Category.Equals(category, StringComparison.OrdinalIgnoreCase));

        return query.OrderByDescending(t => t.Date).ToList();
    }

    /// <summary>
    /// Get top merchants by spending amount
    /// </summary>
    public List<(string Merchant, string Category, decimal TotalSpent, int TransactionCount)> GetTopMerchants(
        int topN = 5,
        DateTime? startDate = null,
        DateTime? endDate = null)
    {
        var query = _transactions.Where(t => t.Amount < 0); // Only expenses

        if (startDate.HasValue)
            query = query.Where(t => t.Date >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(t => t.Date <= endDate.Value);

        return query
            .GroupBy(t => new { t.Merchant, t.Category })
            .Select(g => (
                Merchant: g.Key.Merchant,
                Category: g.Key.Category,
                TotalSpent: Math.Abs(g.Sum(t => t.Amount)),
                TransactionCount: g.Count()
            ))
            .OrderByDescending(x => x.TotalSpent)
            .Take(topN)
            .ToList();
    }

    /// <summary>
    /// Get recurring transactions (subscriptions)
    /// </summary>
    public List<Transaction> GetRecurringTransactions(DateTime? startDate = null, DateTime? endDate = null)
    {
        var query = _transactions.Where(t => t.Recurring);

        if (startDate.HasValue)
            query = query.Where(t => t.Date >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(t => t.Date <= endDate.Value);

        return query.OrderByDescending(t => t.Date).ToList();
    }

    /// <summary>
    /// Get summary statistics for a time period
    /// </summary>
    public (decimal TotalIncome, decimal TotalExpenses, decimal NetBalance, Dictionary<string, decimal> CategoryBreakdown) GetSummaryStatistics(
        DateTime? startDate = null,
        DateTime? endDate = null)
    {
        var query = _transactions.AsEnumerable();

        if (startDate.HasValue)
            query = query.Where(t => t.Date >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(t => t.Date <= endDate.Value);

        var transactions = query.ToList();
        var totalIncome = transactions.Where(t => t.Amount > 0).Sum(t => t.Amount);
        var totalExpenses = Math.Abs(transactions.Where(t => t.Amount < 0).Sum(t => t.Amount));
        var netBalance = totalIncome - totalExpenses;

        var categoryBreakdown = transactions
            .Where(t => t.Amount < 0)
            .GroupBy(t => t.Category)
            .ToDictionary(
                g => g.Key,
                g => Math.Abs(g.Sum(t => t.Amount))
            );

        return (totalIncome, totalExpenses, netBalance, categoryBreakdown);
    }

    /// <summary>
    /// Get spending by time of day (for identifying late-night delivery patterns)
    /// </summary>
    public Dictionary<string, List<Transaction>> GetTransactionsByTimeOfDay(string category, DateTime? startDate = null, DateTime? endDate = null)
    {
        var query = _transactions
            .Where(t => t.Category.Equals(category, StringComparison.OrdinalIgnoreCase));

        if (startDate.HasValue)
            query = query.Where(t => t.Date >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(t => t.Date <= endDate.Value);

        return query
            .GroupBy(t => t.Date.Hour < 21 ? "BeforeNine" : "AfterNine")
            .ToDictionary(g => g.Key, g => g.ToList());
    }

    /// <summary>
    /// Compare spending between two time periods
    /// </summary>
    public (decimal Period1Total, decimal Period2Total, decimal Change, double ChangePercent) ComparePeriodsSpending(
        DateTime period1Start,
        DateTime period1End,
        DateTime period2Start,
        DateTime period2End,
        string? category = null)
    {
        var query1 = _transactions.Where(t => t.Date >= period1Start && t.Date <= period1End && t.Amount < 0);
        var query2 = _transactions.Where(t => t.Date >= period2Start && t.Date <= period2End && t.Amount < 0);

        if (!string.IsNullOrEmpty(category))
        {
            query1 = query1.Where(t => t.Category.Equals(category, StringComparison.OrdinalIgnoreCase));
            query2 = query2.Where(t => t.Category.Equals(category, StringComparison.OrdinalIgnoreCase));
        }

        var period1Total = Math.Abs(query1.Sum(t => t.Amount));
        var period2Total = Math.Abs(query2.Sum(t => t.Amount));
        var change = period2Total - period1Total;
        var changePercent = period1Total > 0 ? (double)(change / period1Total * 100) : 0;

        return (period1Total, period2Total, change, changePercent);
    }

    /// <summary>
    /// Get average transaction amount by day of week
    /// </summary>
    public Dictionary<string, decimal> GetAverageSpendingByDayOfWeek(DateTime? startDate = null, DateTime? endDate = null)
    {
        var query = _transactions.Where(t => t.Amount < 0);

        if (startDate.HasValue)
            query = query.Where(t => t.Date >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(t => t.Date <= endDate.Value);

        return query
            .GroupBy(t => t.Date.DayOfWeek)
            .ToDictionary(
                g => g.Key.ToString(),
                g => Math.Abs(g.Average(t => t.Amount))
            );
    }

    /// <summary>
    /// Detect potentially suspicious transactions
    /// </summary>
    public List<Transaction> DetectSuspiciousTransactions()
    {
        // Simple heuristics: foreign merchants, unusual amounts, etc.
        var avgAmount = Math.Abs(_transactions.Where(t => t.Amount < 0).Average(t => t.Amount));
        var suspiciousThreshold = avgAmount * 3;

        return _transactions
            .Where(t => t.Amount < 0 && (
                Math.Abs(t.Amount) > suspiciousThreshold ||
                t.Merchant.Contains("Booking", StringComparison.OrdinalIgnoreCase) ||
                t.Merchant.Contains("AliExpress", StringComparison.OrdinalIgnoreCase)
            ))
            .OrderByDescending(t => t.Date)
            .ToList();
    }
}

/// <summary>
/// CSV mapping configuration for Transaction class
/// </summary>
public sealed class TransactionMap : ClassMap<Transaction>
{
    public TransactionMap()
    {
        Map(m => m.Date).Name("date");
        Map(m => m.Merchant).Name("merchant");
        Map(m => m.Amount).Name("amount");
        Map(m => m.Currency).Name("currency");
        Map(m => m.Category).Name("category");
        Map(m => m.Account).Name("account");
        Map(m => m.Recurring).Name("recurring");
    }
}
