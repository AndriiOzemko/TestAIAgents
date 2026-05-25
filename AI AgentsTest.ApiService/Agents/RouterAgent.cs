using AI_AgentsTest.ApiService.Models;
using OpenAI.Chat;
using System.Diagnostics;
using System.Text.Json;

namespace AI_AgentsTest.ApiService.Agents;

/// <summary>
/// Router agent that classifies user intent and determines which specialist agent to invoke
/// </summary>
public class RouterAgent
{
    private readonly ChatClient _chatClient;
    private readonly ILogger<RouterAgent> _logger;

    public RouterAgent(
        ChatClient chatClient,
        ILogger<RouterAgent> logger)
    {
        _chatClient = chatClient;
        _logger = logger;
    }

    public async Task<(QueryIntent Intent, AgentCall AgentCall)> ClassifyIntentAsync(
        string userQuery, 
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var agentCall = new AgentCall
        {
            AgentName = "RouterAgent",
            Timestamp = DateTime.UtcNow
        };

        try
        {
            var systemPrompt = @"Ти — Router, що класифікує фінансові запити користувача.

Визнач intent запиту та поверни ЛИШЕ JSON у такому форматі:
{
  ""intent"": ""Statistics"" | ""Advice"" | ""Analysis"" | ""Fraud"" | ""OutOfScope"",
  ""explanation"": ""короткий опис чому обрано цей intent""
}

ТИПИ INTENT:
- Statistics: Factual queries про витрати/доходи (""Скільки витратив на каву?"", ""Топ-5 категорій"")
- Advice: Запити на поради щодо економії (""Де можна зекономити?"", ""Які підписки можна скасувати?"")
- Analysis: Складний multi-step аналіз (""Порівняти цей рік з минулим"", ""Чи буду у плюсі цього місяця?"")
- Fraud: Підозрілі транзакції, fraud, безпека
- OutOfScope: Запити поза межами (акції, інвестиції, кредити від банку)

Поверни ТІЛЬКИ JSON, без додаткового тексту.";

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage(systemPrompt),
                new UserChatMessage(userQuery)
            };

            var response = await _chatClient.CompleteChatAsync(messages);

            stopwatch.Stop();

            // Parse JSON response
            var content = response.Value.Content[0].Text ?? "{}";
            var classification = JsonSerializer.Deserialize<IntentClassificationDto>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            // Parse intent string to enum
            var intent = QueryIntent.OutOfScope;
            if (classification != null && !string.IsNullOrEmpty(classification.Intent))
            {
                if (Enum.TryParse<QueryIntent>(classification.Intent, true, out var parsedIntent))
                {
                    intent = parsedIntent;
                }
            }

            // Calculate metrics
            var tokens = response.Value.Usage?.TotalTokenCount ?? 0;
            var cost = tokens * 0.03m / 1000; // Approximate cost

            agentCall.LatencyMs = stopwatch.ElapsedMilliseconds;
            agentCall.Tokens = tokens;
            agentCall.Cost = cost;

            _logger.LogInformation("Router classified intent as {Intent} for query: {Query}", intent, userQuery);

            return (intent, agentCall);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error classifying intent");
            stopwatch.Stop();
            agentCall.LatencyMs = stopwatch.ElapsedMilliseconds;
            return (QueryIntent.OutOfScope, agentCall);
        }
    }

    private class IntentClassificationDto
    {
        public string Intent { get; set; } = string.Empty;
        public string Explanation { get; set; } = string.Empty;
    }
}
