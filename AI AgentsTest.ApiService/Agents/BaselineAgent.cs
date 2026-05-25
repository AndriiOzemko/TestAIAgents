using AI_AgentsTest.ApiService.Models;
using Microsoft.Agents.AI;
using System.Diagnostics;

namespace AI_AgentsTest.ApiService.Agents;

/// <summary>
/// Single-agent baseline that handles all query types with all tools
/// Using Microsoft Agent Framework AIAgent
/// </summary>
public class BaselineAgent
{
    private readonly AIAgent _agent;
    private readonly ILogger<BaselineAgent> _logger;

    public BaselineAgent(
        AIAgent agent,
        ILogger<BaselineAgent> logger)
    {
        _agent = agent;
        _logger = logger;
    }

    public async Task<QueryResponse> ProcessQueryAsync(string userQuery, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var trace = new TraceInfo();
        var agentCall = new AgentCall
        {
            AgentName = "BaselineAgent",
            Timestamp = DateTime.UtcNow
        };

        try
        {
            var agentStopwatch = Stopwatch.StartNew();
            var response = await _agent.RunAsync(userQuery, cancellationToken: cancellationToken);

            agentStopwatch.Stop();
            agentCall.LatencyMs = agentStopwatch.ElapsedMilliseconds;

            trace.PromptTokens = 0;
            trace.CompletionTokens = 0;
            trace.TotalTokens = 0;

            agentCall.Tokens = trace.TotalTokens;

            // Calculate cost (GPT-4 pricing: $0.03/1K prompt, $0.06/1K completion)
            var cost = (trace.PromptTokens * 0.03m / 1000) + (trace.CompletionTokens * 0.06m / 1000);
            agentCall.Cost = cost;
            trace.CostUsd = cost;
            trace.CostBreakdownByAgent["BaselineAgent"] = cost;

            trace.AgentCalls.Add(agentCall);

            stopwatch.Stop();
            trace.LatencyMs = stopwatch.ElapsedMilliseconds;

            return new QueryResponse
            {
                Answer = string.IsNullOrWhiteSpace(response.Text)
                    ? "Вибач, не вдалося згенерувати відповідь."
                    : response.Text,
                Trace = trace
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing query with baseline agent");

            stopwatch.Stop();
            trace.LatencyMs = stopwatch.ElapsedMilliseconds;
            agentCall.LatencyMs = stopwatch.ElapsedMilliseconds;
            trace.AgentCalls.Add(agentCall);

            return new QueryResponse
            {
                Answer = $"Вибач, виникла помилка при обробці запиту: {ex.Message}",
                Trace = trace
            };
        }
    }
}
