// Copyright (c) Microsoft. All rights reserved.

using System.Text.Json;
using WebApplication1.Models;

namespace DevUI_Step01_BasicUsage;

internal static class FinancialTools
{
    public static string GetReferenceDate(DateTime latestDate)
    {
        return JsonSerializer.Serialize(new
        {
            ReferenceDate = latestDate,
            Description = "This is the latest transaction date in the dataset. Treat this as 'today' when calculating relative periods."
        });
    }

    public static string GetSpendingByCategory(List<Transaction> transactions, string category, DateTime dateFrom, DateTime dateTo)
    {
        var filtered = transactions
            .Where(t => t.Category.Equals(category, StringComparison.OrdinalIgnoreCase)
                        && t.Date >= dateFrom
                        && t.Date < dateTo
                        && t.Amount < 0)
            .ToList();

        var total = Math.Abs(filtered.Sum(t => t.Amount));
        return JsonSerializer.Serialize(new
        {
            Category = category,
            DateFrom = dateFrom,
            DateTo = dateTo,
            TransactionCount = filtered.Count,
            TotalSpent = total,
            Currency = "USD"
        });
    }

    public static string GetTopExpenseCategories(List<Transaction> transactions, DateTime dateFrom, DateTime dateTo, int topN)
    {
        var top = transactions
            .Where(t => t.Date >= dateFrom && t.Date < dateTo && t.Amount < 0)
            .GroupBy(t => t.Category)
            .Select(g => new { Category = g.Key, TotalSpent = Math.Abs(g.Sum(x => x.Amount)) })
            .OrderByDescending(x => x.TotalSpent)
            .Take(Math.Max(topN, 1))
            .ToList();

        return JsonSerializer.Serialize(new
        {
            DateFrom = dateFrom,
            DateTo = dateTo,
            TopCategories = top
        });
    }

    public static string GetLastPaymentByMerchant(List<Transaction> transactions, string merchant)
    {
        var tx = transactions
            .Where(t => t.Merchant.Contains(merchant, StringComparison.OrdinalIgnoreCase) && t.Amount < 0)
            .OrderByDescending(t => t.Date)
            .FirstOrDefault();

        return JsonSerializer.Serialize(new
        {
            MerchantQuery = merchant,
            Found = tx is not null,
            LastPaymentDate = tx?.Date,
            LastPaymentAmount = tx is null ? (decimal?)null : Math.Abs(tx.Amount),
            tx?.Currency,
            tx?.Category
        });
    }

    public static string GetSubscriptionsSummary(List<Transaction> transactions, DateTime dateFrom, DateTime dateTo)
    {
        var subs = transactions
            .Where(t => t.Date >= dateFrom && t.Date < dateTo && t.Amount < 0 && (t.Recurring || t.Category.Equals("subscriptions", StringComparison.OrdinalIgnoreCase)))
            .GroupBy(t => t.Merchant)
            .Select(g => new
            {
                Merchant = g.Key,
                TotalSpent = Math.Abs(g.Sum(x => x.Amount)),
                Count = g.Count(),
                LastPayment = g.Max(x => x.Date)
            })
            .OrderByDescending(x => x.TotalSpent)
            .ToList();

        return JsonSerializer.Serialize(new
        {
            DateFrom = dateFrom,
            DateTo = dateTo,
            TotalSubscriptionsSpent = subs.Sum(x => x.TotalSpent),
            Subscriptions = subs
        });
    }

    public static string GetCreditCardSummary(List<Transaction> transactions, DateTime dateFrom, DateTime dateTo)
    {
        var cardSpend = transactions
            .Where(t => t.Date >= dateFrom && t.Date < dateTo && t.Account.Equals("credit_card", StringComparison.OrdinalIgnoreCase) && t.Amount < 0)
            .Sum(t => Math.Abs(t.Amount));

        var cardPayments = transactions
            .Where(t => t.Date >= dateFrom && t.Date < dateTo && t.Category.Equals("credit_payment", StringComparison.OrdinalIgnoreCase))
            .Sum(t => t.Amount > 0 ? t.Amount : Math.Abs(t.Amount));

        return JsonSerializer.Serialize(new
        {
            DateFrom = dateFrom,
            DateTo = dateTo,
            CreditCardSpending = cardSpend,
            CreditCardPayments = cardPayments,
            EstimatedDelta = cardSpend - cardPayments,
            Currency = "USD"
        });
    }

    public static string CompareYearlyExpenses(List<Transaction> transactions, int yearA, int yearB)
    {
        var a = transactions.Where(t => t.Date.Year == yearA && t.Amount < 0).Sum(t => Math.Abs(t.Amount));
        var b = transactions.Where(t => t.Date.Year == yearB && t.Amount < 0).Sum(t => Math.Abs(t.Amount));
        var delta = b - a;
        var pct = a == 0 ? 0 : delta / a * 100;

        return JsonSerializer.Serialize(new
        {
            YearA = yearA,
            ExpenseA = a,
            YearB = yearB,
            ExpenseB = b,
            Change = delta,
            ChangePercent = pct,
            Currency = "USD"
        });
    }

    public static string ForecastMonthClose(List<Transaction> transactions, int year, int month)
    {
        var start = new DateTime(year, month, 1);
        var end = start.AddMonths(1);
        var monthTx = transactions.Where(t => t.Date >= start && t.Date < end).ToList();

        var income = monthTx.Where(t => t.Amount > 0).Sum(t => t.Amount);
        var expenses = monthTx.Where(t => t.Amount < 0).Sum(t => Math.Abs(t.Amount));
        var netSoFar = income - expenses;

        var now = DateTime.UtcNow;
        var day = Math.Clamp(now.Month == month && now.Year == year ? now.Day : DateTime.DaysInMonth(year, month), 1, DateTime.DaysInMonth(year, month));
        var daysInMonth = DateTime.DaysInMonth(year, month);
        var projectedNet = day == 0 ? netSoFar : netSoFar / day * daysInMonth;

        return JsonSerializer.Serialize(new
        {
            Year = year,
            Month = month,
            IncomeSoFar = income,
            ExpensesSoFar = expenses,
            NetSoFar = netSoFar,
            ProjectedMonthNet = projectedNet,
            Currency = "USD"
        });
    }

    public static string SimulateCategoryReduction(List<Transaction> transactions, string category, double reductionPercent, int months)
    {
        var end = DateTime.UtcNow;
        var start = end.AddMonths(-Math.Max(months, 1));
        var spent = transactions
            .Where(t => t.Date >= start && t.Date <= end && t.Amount < 0 && t.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
            .Sum(t => Math.Abs(t.Amount));

        var savings = spent * (decimal)(Math.Clamp(reductionPercent, 0, 100) / 100d);

        return JsonSerializer.Serialize(new
        {
            Category = category,
            ReductionPercent = reductionPercent,
            PeriodMonths = months,
            BaselineSpend = spent,
            EstimatedSavings = savings,
            Currency = "USD"
        });
    }
}
