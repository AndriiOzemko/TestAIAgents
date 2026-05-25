// Copyright (c) Microsoft. All rights reserved.

using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Extensions.AI;
using WebApplication1.Models;

namespace DevUI_Step01_BasicUsage.Agents;

/// <summary>
/// Single-agent baseline financial advisor that uses direct tool access.
/// This is the original implementation kept as a baseline for comparison.
/// </summary>
public static class SingleAgentBaseline
{
    public static void RegisterFinancialAdvisor(
        this IHostApplicationBuilder builder,
        List<Transaction> transactions,
        DateTime latestDate)
    {
        builder.AddAIAgent("financial-advisor", $@"Ти — Financial Advisor помічник.

ВАЖЛИВО: Поточна дата (""сьогодні"") — {latestDate:yyyy-MM-dd}. Це остання дата з доступних транзакцій.
Коли користувач питає про ""цей місяць"", ""минулий місяць"", ""цей рік"" — розраховуй відносно {latestDate:yyyy-MM-dd}.

Правила:
1) Використовуй ТІЛЬКИ дані з tools, не вигадуй цифри.
2) Для статистики відповідай коротко, з конкретними числами та періодом.
3) Для порад давай actionable-кроки, що можна виконати одразу.
4) Для multi-step запитів виконуй декілька tool викликів і синтезуй висновок.
5) Мова відповіді: українська.
6) Якщо користувач не уточнює категорію - використовуй всі доступні категорії.
7) Якщо користувач не уточнює період - використовуй весь доступний період.")
            .WithAITools(
                AIFunctionFactory.Create(() => FinancialTools.GetReferenceDate(latestDate), name: "get_reference_date", description: "Returns the current reference date ('today') based on the latest transaction in the dataset. Use this to calculate relative periods like 'this month', 'last month', etc."),
                AIFunctionFactory.Create((string category, DateTime dateFrom, DateTime dateTo) => FinancialTools.GetSpendingByCategory(transactions, category, dateFrom, dateTo), name: "get_spending_by_category"),
                AIFunctionFactory.Create((DateTime dateFrom, DateTime dateTo, int topN) => FinancialTools.GetTopExpenseCategories(transactions, dateFrom, dateTo, topN), name: "get_top_expense_categories"),
                AIFunctionFactory.Create((string merchant) => FinancialTools.GetLastPaymentByMerchant(transactions, merchant), name: "get_last_payment_by_merchant"),
                AIFunctionFactory.Create((DateTime dateFrom, DateTime dateTo) => FinancialTools.GetSubscriptionsSummary(transactions, dateFrom, dateTo), name: "get_subscriptions_summary"),
                AIFunctionFactory.Create((DateTime dateFrom, DateTime dateTo) => FinancialTools.GetCreditCardSummary(transactions, dateFrom, dateTo), name: "get_credit_card_summary"),
                AIFunctionFactory.Create((int yearA, int yearB) => FinancialTools.CompareYearlyExpenses(transactions, yearA, yearB), name: "compare_yearly_expenses"),
                AIFunctionFactory.Create((int year, int month) => FinancialTools.ForecastMonthClose(transactions, year, month), name: "forecast_month_close"),
                AIFunctionFactory.Create((string category, double reductionPercent, int months) => FinancialTools.SimulateCategoryReduction(transactions, category, reductionPercent, months), name: "simulate_category_reduction")
            );
    }
}
