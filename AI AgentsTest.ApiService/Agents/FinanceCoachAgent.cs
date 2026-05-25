using AI_AgentsTest.ApiService.Models;
using OpenAI.Chat;
using System.Diagnostics;

namespace AI_AgentsTest.ApiService.Agents;

/// <summary>
/// Finance Coach agent - formulates friendly, actionable recommendations based on data
/// </summary>
public class FinanceCoachAgent
{
    private readonly ChatClient _chatClient;
    private readonly ILogger<FinanceCoachAgent> _logger;

    public FinanceCoachAgent(
        ChatClient chatClient,
        ILogger<FinanceCoachAgent> logger)
    {
        _chatClient = chatClient;
        _logger = logger;
    }

    public async Task<(string Advice, AgentCall AgentCall)> GenerateAdviceAsync(
        string userQuery,
        string dataSummary,
        QueryIntent intent,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var agentCall = new AgentCall
        {
            AgentName = "FinanceCoachAgent",
            Timestamp = DateTime.UtcNow
        };

        try
        {
            var systemPrompt = @"Ти — Finance Coach у команді Personal Finance Coach.
Твоє завдання: на основі даних від Data Analyst сформувати дружню відповідь з actionable-рекомендаціями.

ПРАВИЛА:
1. Спілкуйся на ""ти"", дружній тон, без менторства
2. Використовуй ЛИШЕ числа з Data Summary — ніяких вигадок
3. Давай КОНКРЕТНІ actionable-кроки (""відпишись від Sportlife через додаток"", ""замов доставку до 21:00"")
4. Для Advice intent — обов'язково пропонуй 2-3 конкретні кроки
5. Для Statistics intent — просто подай дані у зрозумілій формі
6. Для Analysis intent — синтезуй висновки з декількох джерел даних
7. Будь емпатичним у стресових темах

ПРИКЛАД ACTIONABLE-КРОКУ:
❌ ""Consider reducing dining out"" 
✅ ""Ти витратив $180 на Glovo, з яких $108 (60%) — після 21:00. Спробуй замовляти до дев'ятої вечора — це заощадить ~$100/місяць""

Відповідь має бути корисною, конкретною та дружньою.";

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage(systemPrompt),
                new UserChatMessage($@"User Query: {userQuery}
Intent: {intent}

Data Summary from Data Analyst:
{dataSummary}

Сформуй відповідь користувачу на основі цих даних.")
            };

            var response = await _chatClient.CompleteChatAsync(messages);

            stopwatch.Stop();

            // Calculate metrics
            var tokens = response.Value.Usage?.TotalTokenCount ?? 0;
            var cost = CalculateCost(tokens);

            agentCall.LatencyMs = stopwatch.ElapsedMilliseconds;
            agentCall.Tokens = tokens;
            agentCall.Cost = cost;

            var advice = response.Value.Content[0].Text ?? "Вибач, не вдалося згенерувати пораду.";

            _logger.LogInformation("Finance Coach generated advice");

            return (advice, agentCall);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in Finance Coach agent");
            stopwatch.Stop();
            agentCall.LatencyMs = stopwatch.ElapsedMilliseconds;
            return ("Вибач, виникла помилка при формуванні рекомендацій.", agentCall);
        }
    }

    private decimal CalculateCost(int tokens)
    {
        // GPT-4 pricing estimate
        return tokens * 0.045m / 1000;
    }
}
