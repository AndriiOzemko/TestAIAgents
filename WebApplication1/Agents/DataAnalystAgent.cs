// Copyright (c) Microsoft. All rights reserved.

using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using WebApplication1.Models;

namespace DevUI_Step01_BasicUsage.Agents;

/// <summary>
/// Data Analyst Agent - calls tools and retrieves precise data from transactions
/// </summary>
public class DataAnalystAgent
{
    private readonly IChatClient _chatClient;
    private readonly List<Transaction> _transactions;
    private readonly DateTime _latestDate;
    private readonly ILogger<DataAnalystAgent> _logger;

    public DataAnalystAgent(
        IChatClient chatClient,
        List<Transaction> transactions, 
        LatestDateProvider latestDateProvider,
        ILogger<DataAnalystAgent> logger)
    {
        _chatClient = chatClient;
        _transactions = transactions;
        _latestDate = latestDateProvider.Value;
        _logger = logger;
    }

    public AIAgent CreateWorkflowAgent()
    {
        _logger.LogInformation("Creating DataAnalyst workflow agent.");

        return new ChatClientAgent(_chatClient, $"""
Ти — Data Analyst Agent. Твоя задача — викликати необхідні tools і отримати точні дані з транзакцій.

ВАЖЛИВО: Поточна дата ("сьогодні") — {_latestDate:yyyy-MM-dd}.

Коли користувач питає про "цей місяць", "минулий місяць", "цей рік" — розраховуй відносно {_latestDate:yyyy-MM-dd}.

Правила:
1) Використовуй ТІЛЬКИ дані з tools, не вигадуй цифри.
2) Повертай короткий data summary українською мовою.
3) Якщо запит не фінансовий — поверни OutOfScope.
""", 
name:"data-analyst-agent", 
tools: CreateTools());
    }

    public IList<AITool> CreateTools()
    {
        return
        [
            AIFunctionFactory.Create(() => FinancialTools.GetReferenceDate(_latestDate), name: "get_reference_date", description: "Returns reference date based on latest transaction."),
            AIFunctionFactory.Create((string category, DateTime dateFrom, DateTime dateTo) => FinancialTools.GetSpendingByCategory(_transactions, category, dateFrom, dateTo), name: "get_spending_by_category"),
            AIFunctionFactory.Create((DateTime dateFrom, DateTime dateTo, int topN) => FinancialTools.GetTopExpenseCategories(_transactions, dateFrom, dateTo, topN), name: "get_top_expense_categories"),
            AIFunctionFactory.Create((DateTime dateFrom, DateTime dateTo) => FinancialTools.GetSubscriptionsSummary(_transactions, dateFrom, dateTo), name: "get_subscriptions_summary"),
            AIFunctionFactory.Create((DateTime dateFrom, DateTime dateTo) => FinancialTools.GetCreditCardSummary(_transactions, dateFrom, dateTo), name: "get_credit_card_summary"),
            AIFunctionFactory.Create((int yearA, int yearB) => FinancialTools.CompareYearlyExpenses(_transactions, yearA, yearB), name: "compare_yearly_expenses"),
            AIFunctionFactory.Create((int year, int month) => FinancialTools.ForecastMonthClose(_transactions, year, month), name: "forecast_month_close"),
            AIFunctionFactory.Create((string category, double reductionPercent, int months) => FinancialTools.SimulateCategoryReduction(_transactions, category, reductionPercent, months), name: "simulate_category_reduction")
        ];
    }
}
