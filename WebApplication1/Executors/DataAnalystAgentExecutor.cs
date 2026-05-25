using DevUI_Step01_BasicUsage;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using System.Text.Json;
using WebApplication1.Models;

namespace WebApplication1.Executors
{
    //[YieldsOutput(typeof(ExtractedTransactionData))]
    internal sealed partial class DataAnalystAgentExecutor : Executor<ChatMessage, ExtractedTransactionData>
    {
        private readonly AIAgent _agent;
        private AgentSession? _session;
        private DateTime _latestDate = new DateTime(2025, 11, 4);
        private readonly List<Models.Transaction> _transactions;
        private List<ChatMessage> _messages = [];

        public DataAnalystAgentExecutor(IChatClient chatClient, List<Models.Transaction> transactions)
            : base("DataAnalystAgentExecutor")
        {
            _transactions = transactions;
            ChatClientAgentOptions agentOptions = new()
            {
                ChatOptions = new()
                {
                    Instructions = $"""
Ти — Data Analyst Agent. Твоя задача — викликати необхідні tools і отримати точні дані з транзакцій.

ВАЖЛИВО: Поточна дата ("сьогодні") — {_latestDate:yyyy-MM-dd}.

Коли користувач питає про "цей місяць", "минулий місяць", "цей рік" — розраховуй відносно {_latestDate:yyyy-MM-dd}.

Правила:
1) Використовуй ТІЛЬКИ дані з tools, не вигадуй цифри.
2) Повертай короткий data summary українською мовою.
3) Якщо запит не фінансовий — поверни OutOfScope.
""",
                    ResponseFormat = Microsoft.Extensions.AI.ChatResponseFormat.ForJsonSchema<ExtractedTransactionData>(),
                    Tools = CreateTools(),
                }
            };

            _agent = new ChatClientAgent(chatClient, agentOptions);
        }

        public override async ValueTask<ExtractedTransactionData> HandleAsync(ChatMessage messages, IWorkflowContext context, CancellationToken cancellationToken = default)
        {
            _session ??= await _agent.CreateSessionAsync(cancellationToken);

            var result = await _agent.RunAsync(messages.RenderText(), _session, cancellationToken: cancellationToken);

            var data = JsonSerializer.Deserialize<ExtractedTransactionData>(result.Text, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? throw new InvalidOperationException("Failed to deserialize analyst result.");

            data.UserQuestion = messages.RenderText();
            data.ExtractedDataJson = result.Text;

            return data;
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
                AIFunctionFactory.Create((string category, double reductionPercent, int months) => FinancialTools.SimulateCategoryReduction(_transactions, category, reductionPercent, months), name: "simulate_category_reduction"),
            ];
        }

        
    }
}

