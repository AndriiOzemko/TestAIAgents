using AI_AgentsTest.ApiService.Models;
using AI_AgentsTest.ApiService.Tools;
using OpenAI.Chat;
using System.Diagnostics;
using System.Text.Json;

namespace AI_AgentsTest.ApiService.Agents;

/// <summary>
/// Data Analyst agent - retrieves precise numbers from transaction data using tools
/// </summary>
public class DataAnalystAgent
{
    private readonly ChatClient _chatClient;
    private readonly FinancialDataTools _tools;
    private readonly ILogger<DataAnalystAgent> _logger;

    public DataAnalystAgent(
        ChatClient chatClient,
        FinancialDataTools tools,
        ILogger<DataAnalystAgent> logger)
    {
        _chatClient = chatClient;
        _tools = tools;
        _logger = logger;
    }

    public async Task<(string DataSummary, List<ToolCall> ToolCalls, AgentCall AgentCall)> AnalyzeDataAsync(
        string userQuery,
        QueryIntent intent,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var toolCalls = new List<ToolCall>();
        var agentCall = new AgentCall
        {
            AgentName = "DataAnalystAgent",
            Timestamp = DateTime.UtcNow
        };

        try
        {
            var systemPrompt = @"Ти — Data Analyst у команді Personal Finance Coach.
Твоє завдання: викликати потрібні tools і отримати ТОЧНІ ЧИСЛА з транзакцій користувача.

ПРАВИЛА:
1. Викликай tools для отримання даних
2. Поверни структурований звіт з конкретними цифрами
3. НЕ давай рекомендацій — це робить Finance Coach
4. НЕ вигадуй цифри — використовуй ТІЛЬКИ дані з tools
5. Якщо потрібно декілька запитів — роби декілька tool calls

ДОСТУПНІ КАТЕГОРІЇ: coffee, groceries, restaurants, delivery, transport, entertainment, shopping, health, subscriptions, utilities, salary, credit_payment, travel

Формат відповіді: структурований звіт з числами та фактами.";

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage(systemPrompt),
                new UserChatMessage($"Intent: {intent}\nQuery: {userQuery}")
            };

            // For now, skip tool calling in DataAnalyst - will be added later
            var chatOptions = new ChatCompletionOptions
            {
                Temperature = 0.3f, // Lower temperature for factual data
                MaxOutputTokenCount = 1000
            };

            var response = await _chatClient.CompleteChatAsync(messages, chatOptions, cancellationToken);

            stopwatch.Stop();

            // Extract tool calls (disabled for now)
            // Tool calling will be re-enabled after fixing the API usage

            // Calculate metrics
            var tokens = response.Value.Usage?.TotalTokenCount ?? 0;
            var cost = CalculateCost(tokens);

            agentCall.LatencyMs = stopwatch.ElapsedMilliseconds;
            agentCall.Tokens = tokens;
            agentCall.Cost = cost;

            var dataSummary = response.Value.Content[0].Text ?? "Не вдалося отримати дані.";

            _logger.LogInformation("Data Analyst completed analysis with {ToolCount} tool calls", toolCalls.Count);

            return (dataSummary, toolCalls, agentCall);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in Data Analyst agent");
            stopwatch.Stop();
            agentCall.LatencyMs = stopwatch.ElapsedMilliseconds;
            return ("Помилка при аналізі даних.", toolCalls, agentCall);
        }
    }

    private decimal CalculateCost(int tokens)
    {
        // GPT-4 pricing estimate
        return tokens * 0.045m / 1000; // Average of prompt and completion
    }
}
