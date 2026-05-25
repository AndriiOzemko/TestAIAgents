using AI_AgentsTest.ApiService.Models;
using System.Diagnostics;

namespace AI_AgentsTest.ApiService.Agents;

/// <summary>
/// Multi-agent crew orchestrator that coordinates the workflow:
/// User Query → Router → Data Analyst → Finance Coach → Safety → Final Answer
/// </summary>
public class MultiAgentCrew
{
    private readonly RouterAgent _router;
    private readonly DataAnalystAgent _dataAnalyst;
    private readonly FinanceCoachAgent _financeCoach;
    private readonly SafetyAgent _safety;
    private readonly ILogger<MultiAgentCrew> _logger;

    public MultiAgentCrew(
        RouterAgent router,
        DataAnalystAgent dataAnalyst,
        FinanceCoachAgent financeCoach,
        SafetyAgent safety,
        ILogger<MultiAgentCrew> logger)
    {
        _router = router;
        _dataAnalyst = dataAnalyst;
        _financeCoach = financeCoach;
        _safety = safety;
        _logger = logger;
    }

    public async Task<QueryResponse> ProcessQueryAsync(string userQuery, CancellationToken cancellationToken = default)
    {
        var overallStopwatch = Stopwatch.StartNew();
        var trace = new TraceInfo();

        try
        {
            _logger.LogInformation("Multi-agent crew processing query: {Query}", userQuery);

            // Step 1: Router - Classify intent
            _logger.LogInformation("Step 1: Router classifying intent...");
            var (intent, routerCall) = await _router.ClassifyIntentAsync(userQuery, cancellationToken);
            trace.AgentCalls.Add(routerCall);
            _logger.LogInformation("Router classified intent as: {Intent}", intent);

            // Handle OutOfScope immediately
            if (intent == QueryIntent.OutOfScope)
            {
                var outOfScopeResponse = @"Вибач, але це питання виходить за межі моїх можливостей. 

Я можу допомогти тобі з:
• Аналізом витрат за категоріями
• Порадами щодо економії на основі твоїх транзакцій
• Виявленням забутих підписок
• Порівнянням витрат за різні періоди
• Перевіркою балансу та статистики

Поставте питання про свої фінанси, і я з радістю допоможу! 💰";

                var (finalOutOfScope, _, safetyCall) = await _safety.PerformSafetyCheckAsync(
                    userQuery, 
                    outOfScopeResponse, 
                    intent, 
                    cancellationToken);

                trace.AgentCalls.Add(safetyCall);
                CalculateTotalMetrics(trace);
                overallStopwatch.Stop();
                trace.LatencyMs = overallStopwatch.ElapsedMilliseconds;

                return new QueryResponse
                {
                    Answer = finalOutOfScope,
                    Trace = trace
                };
            }

            // Step 2: Data Analyst - Retrieve data
            _logger.LogInformation("Step 2: Data Analyst retrieving data...");
            var (dataSummary, toolCalls, analystCall) = await _dataAnalyst.AnalyzeDataAsync(
                userQuery, 
                intent, 
                cancellationToken);
            trace.AgentCalls.Add(analystCall);
            trace.ToolCalls.AddRange(toolCalls);
            _logger.LogInformation("Data Analyst retrieved data with {ToolCount} tool calls", toolCalls.Count);

            // Step 3: Finance Coach - Generate advice
            _logger.LogInformation("Step 3: Finance Coach generating advice...");
            var (advice, coachCall) = await _financeCoach.GenerateAdviceAsync(
                userQuery, 
                dataSummary, 
                intent, 
                cancellationToken);
            trace.AgentCalls.Add(coachCall);
            _logger.LogInformation("Finance Coach generated advice");

            // Step 4: Safety Check - Final validation
            _logger.LogInformation("Step 4: Safety Agent performing final check...");
            var (finalResponse, requiresEscalation, safetyCheckCall) = await _safety.PerformSafetyCheckAsync(
                userQuery, 
                advice, 
                intent, 
                cancellationToken);
            trace.AgentCalls.Add(safetyCheckCall);
            _logger.LogInformation("Safety check completed. Escalation: {Escalation}", requiresEscalation);

            if (requiresEscalation)
            {
                _logger.LogWarning("Query requires escalation to support");
            }

            // Calculate total metrics
            CalculateTotalMetrics(trace);

            overallStopwatch.Stop();
            trace.LatencyMs = overallStopwatch.ElapsedMilliseconds;

            _logger.LogInformation(
                "Multi-agent crew completed. Total latency: {Latency}ms, Total tokens: {Tokens}, Total cost: ${Cost:F4}",
                trace.LatencyMs,
                trace.TotalTokens,
                trace.CostUsd);

            return new QueryResponse
            {
                Answer = finalResponse,
                Trace = trace
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in multi-agent crew processing");

            overallStopwatch.Stop();
            trace.LatencyMs = overallStopwatch.ElapsedMilliseconds;
            CalculateTotalMetrics(trace);

            return new QueryResponse
            {
                Answer = $"Вибач, виникла помилка при обробці запиту: {ex.Message}",
                Trace = trace
            };
        }
    }

    private void CalculateTotalMetrics(TraceInfo trace)
    {
        // Sum up tokens and costs from all agents
        trace.TotalTokens = trace.AgentCalls.Sum(a => a.Tokens);
        trace.PromptTokens = (int)(trace.TotalTokens * 0.6); // Approximate split
        trace.CompletionTokens = (int)(trace.TotalTokens * 0.4);
        trace.CostUsd = trace.AgentCalls.Sum(a => a.Cost);

        // Cost breakdown by agent
        trace.CostBreakdownByAgent = trace.AgentCalls
            .GroupBy(a => a.AgentName)
            .ToDictionary(
                g => g.Key,
                g => g.Sum(a => a.Cost)
            );

        // Calculate inter-agent overhead percentage
        var totalTokens = trace.TotalTokens;
        var dataAnalystTokens = trace.AgentCalls
            .Where(a => a.AgentName == "DataAnalystAgent")
            .Sum(a => a.Tokens);

        // Context passing tokens (Router + FinanceCoach + Safety overhead)
        var contextTokens = totalTokens - dataAnalystTokens;
        trace.CostBreakdownByAgent["InterAgentOverhead"] = contextTokens > 0 && totalTokens > 0
            ? (decimal)contextTokens / totalTokens * 100
            : 0;
    }
}
