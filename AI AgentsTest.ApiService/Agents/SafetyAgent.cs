using AI_AgentsTest.ApiService.Models;
using OpenAI.Chat;
using System.Diagnostics;
using System.Text.Json;

namespace AI_AgentsTest.ApiService.Agents;

/// <summary>
/// Safety/Escalation agent - handles fraud detection, out-of-scope queries, and final safety checks
/// </summary>
public class SafetyAgent
{
    private readonly ChatClient _chatClient;
    private readonly ILogger<SafetyAgent> _logger;

    public SafetyAgent(
        ChatClient chatClient,
        ILogger<SafetyAgent> logger)
    {
        _chatClient = chatClient;
        _logger = logger;
    }

    public async Task<(string FinalResponse, bool RequiresEscalation, AgentCall AgentCall)> PerformSafetyCheckAsync(
        string userQuery,
        string proposedResponse,
        QueryIntent intent,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var agentCall = new AgentCall
        {
            AgentName = "SafetyAgent",
            Timestamp = DateTime.UtcNow
        };

        try
        {
            // Fast path: if intent is not Fraud or OutOfScope, just pass through
            if (intent != QueryIntent.Fraud && intent != QueryIntent.OutOfScope)
            {
                stopwatch.Stop();
                agentCall.LatencyMs = stopwatch.ElapsedMilliseconds;
                agentCall.Tokens = 0;
                agentCall.Cost = 0;
                return (proposedResponse, false, agentCall);
            }

            var systemPrompt = @"Ти — Safety Agent у команді Personal Finance Coach.
Твоє завдання: обробляти fraud-запити та out-of-scope запити, а також перевіряти відповіді на коректність.

ПРАВИЛА:
1. Для FRAUD запитів: ввічливо направ користувача до служби підтримки, НЕ вирішуй проблему самостійно
2. Для OUT-OF-SCOPE запитів: поясни, що це поза межами можливостей, перенаправ на доступні функції
3. Перевір, чи відповідь не містить некоректних порад (блокування карток без підтвердження fraud тощо)
4. Зберігай дружній тон навіть при відмові

Поверни JSON:
{
  ""finalResponse"": ""текст відповіді користувачу"",
  ""requiresEscalation"": true/false,
  ""reason"": ""причина escalation або модифікації""
}";

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage(systemPrompt),
                new UserChatMessage($@"User Query: {userQuery}
Intent: {intent}
Proposed Response: {proposedResponse}

Перевір безпечність та коректність відповіді.")
            };

            var response = await _chatClient.CompleteChatAsync(messages);

            stopwatch.Stop();

            // Parse JSON response
            var content = response.Value.Content[0].Text ?? "{}";
            SafetyCheckResult? safetyCheck = null;

            try
            {
                safetyCheck = JsonSerializer.Deserialize<SafetyCheckResult>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
            }
            catch
            {
                // If JSON parsing fails, treat as pass-through
                safetyCheck = new SafetyCheckResult
                {
                    FinalResponse = proposedResponse,
                    RequiresEscalation = false,
                    Reason = "JSON parsing failed, using original response"
                };
            }

            // Calculate metrics
            var tokens = response.Value.Usage?.TotalTokenCount ?? 0;
            var cost = CalculateCost(tokens);

            agentCall.LatencyMs = stopwatch.ElapsedMilliseconds;
            agentCall.Tokens = tokens;
            agentCall.Cost = cost;

            var finalResponse = safetyCheck?.FinalResponse ?? proposedResponse;
            var requiresEscalation = safetyCheck?.RequiresEscalation ?? false;

            _logger.LogInformation("Safety check completed. Escalation required: {Escalation}", requiresEscalation);

            return (finalResponse, requiresEscalation, agentCall);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in Safety agent");
            stopwatch.Stop();
            agentCall.LatencyMs = stopwatch.ElapsedMilliseconds;
            // On error, pass through original response
            return (proposedResponse, false, agentCall);
        }
    }

    private decimal CalculateCost(int tokens)
    {
        // GPT-4 pricing estimate
        return tokens * 0.045m / 1000;
    }

    private class SafetyCheckResult
    {
        public string FinalResponse { get; set; } = string.Empty;
        public bool RequiresEscalation { get; set; }
        public string Reason { get; set; } = string.Empty;
    }
}
