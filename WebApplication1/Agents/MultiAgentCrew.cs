// Copyright (c) Microsoft. All rights reserved.

using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using WebApplication1.Executors;

namespace DevUI_Step01_BasicUsage.Agents;

/// <summary>
/// Multi-agent crew orchestrator that coordinates the workflow:
/// User Query → Data Analyst → Finance Coach → Safety → Final Answer
/// </summary>
public static class MultiAgentCrew
{
    public static void RegisterMultiAgentCrew(this IHostApplicationBuilder builder)
    {
        builder.AddWorkflow("multi-agent-crew-workflow", (sp, key) =>
        {
            DataAnalystAgentExecutor analystAgentExecutor = sp.GetRequiredService<DataAnalystAgentExecutor>();
            DataAnalystAgent dataAnalyst = sp.GetRequiredService<DataAnalystAgent>();
            FinanceCoachAgent financeCoach = sp.GetRequiredService<FinanceCoachAgent>();
            SafetyAgent safety = sp.GetRequiredService<SafetyAgent>();
            ILoggerFactory loggerFactory = sp.GetRequiredService<ILoggerFactory>();            

            AIAgent dataAnalystAgent = new LoggingAgent(
                dataAnalyst.CreateWorkflowAgent(),
                loggerFactory.CreateLogger("DataAnalystAgent"));

            AIAgent financeCoachAgent = new LoggingAgent(
                financeCoach.CreateWorkflowAgent(),
                loggerFactory.CreateLogger("FinanceCoachAgent"));

            AIAgent safetyAgent = new LoggingAgent(
                safety.CreateWorkflowAgent(),
                loggerFactory.CreateLogger("SafetyAgent"));

            var options = new AIAgentHostOptions
            {
                EmitAgentUpdateEvents = true,
                EmitAgentResponseEvents = true,
                ReassignOtherAgentsAsUsers = true,
                ForwardIncomingMessages = true,
            };

            ExecutorBinding writerBinding = dataAnalystAgent.BindAsExecutor(options);

            var workflow = new WorkflowBuilder(writerBinding)
                .AddEdge(writerBinding, financeCoachAgent)
                .AddEdge(financeCoachAgent, safetyAgent)
                .WithOutputFrom(writerBinding, financeCoachAgent, safetyAgent)
                .WithOpenTelemetry()
                .WithName(key)
                .Build();

            return workflow;
        }).AddAsAIAgent("multi-agent-crew", ServiceLifetime.Transient);
    }
}
