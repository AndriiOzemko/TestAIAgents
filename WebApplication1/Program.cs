// Copyright (c) Microsoft. All rights reserved.

using DevUI_Step01_BasicUsage.Agents;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.DevUI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Extensions.AI;
using OpenAI.Chat;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using WebApplication1.Executors;
using WebApplication1.Models;

namespace DevUI_Step01_BasicUsage;

internal static class Program
{
    private static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        var apiKey = builder.Configuration["OPENAI_API_KEY"]
            ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY")
            ?? throw new InvalidOperationException("OPENAI_API_KEY is not set.");

        var transactionsCsvPath = Path.Combine(builder.Environment.ContentRootPath, "Data", "transactions.csv");
        var transactions = LoadTransactions(transactionsCsvPath);
        var latestDate = transactions.Max(t => t.Date);

        ChatClient client = new(model: "gpt-4o", apiKey: apiKey);
        var chatClient = client.AsIChatClient();

        builder.Services.AddSingleton(client); // Register raw ChatClient for multi-agent
        builder.Services.AddChatClient(chatClient);

        // Register multi-agent crew services
        builder.Services.AddSingleton(transactions);
        builder.Services.AddSingleton(new LatestDateProvider(latestDate));
        builder.Services.AddSingleton<DataAnalystAgent>();
        builder.Services.AddSingleton<FinanceCoachAgent>();
        builder.Services.AddSingleton<SafetyAgent>();
        builder.Services.AddSingleton<DataAnalystAgentExecutor>();

        // Register single-agent baseline financial advisor (original implementation)
        builder.RegisterFinancialAdvisor(transactions, latestDate);

        // Register multi-agent crew for DevUI selection
        builder.RegisterMultiAgentCrew();

        builder.Services.AddOpenAIResponses();
        builder.Services.AddOpenAIConversations();
        builder.Services.AddDevUI(options => options.AllowRemoteAccess = true);

        builder.Services.AddCors(options =>
        {
            options.AddPolicy("BlazorFrontend", policy =>
            {
                policy.WithOrigins(
                        "https://localhost:7164",
                        "http://localhost:5289")
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });

        var app = builder.Build();

        app.MapOpenAIResponses();
        app.MapOpenAIConversations();

        app.UseCors("BlazorFrontend");

        // POST /api/finance/query-single  — single-agent baseline
        app.MapPost("/api/finance/query-single", async (
            QueryRequest req,
            IServiceProvider sp,
            CancellationToken ct) =>
        {
            var agent = sp.GetRequiredKeyedService<AIAgent>("financial-advisor");
            var sw = Stopwatch.StartNew();
            var session = await agent.CreateSessionAsync(ct);
            var result = await agent.RunAsync(req.Query, session, cancellationToken: ct);
            sw.Stop();
            var usage = result.Usage;
            var promptTokens = (int)(usage?.InputTokenCount ?? 0);
            var completionTokens = (int)(usage?.OutputTokenCount ?? 0);
            return new QueryResponse
            {
                Answer = result.Text ?? string.Empty,
                Trace = new TraceInfo
                {
                    LatencyMs = sw.ElapsedMilliseconds,
                    PromptTokens = promptTokens,
                    CompletionTokens = completionTokens,
                    TotalTokens = promptTokens + completionTokens,
                    CostUsd = (promptTokens * 2.50m + completionTokens * 10.00m) / 1_000_000m
                }
            };
        });

        // POST /api/finance/query-multi
        app.MapPost("/api/finance/query-multi", async (
            QueryRequest req,
            IServiceProvider sp,
            CancellationToken ct) =>
        {
            var agent = sp.GetRequiredKeyedService<AIAgent>("multi-agent-crew");
            var sw = Stopwatch.StartNew();
            var session = await agent.CreateSessionAsync(ct);
            var result = await agent.RunAsync(req.Query, session, cancellationToken: ct);
            sw.Stop();
            var usageMulti = result.Usage;
            var promptTokensMulti = (int)(usageMulti?.InputTokenCount ?? 0);
            var completionTokensMulti = (int)(usageMulti?.OutputTokenCount ?? 0);
            return new QueryResponse
            {
                Answer = result.Text ?? string.Empty,
                Trace = new TraceInfo
                {
                    LatencyMs = sw.ElapsedMilliseconds,
                    PromptTokens = promptTokensMulti,
                    CompletionTokens = completionTokensMulti,
                    TotalTokens = promptTokensMulti + completionTokensMulti,
                    CostUsd = (promptTokensMulti * 2.50m + completionTokensMulti * 10.00m) / 1_000_000m
                }
            };
        });

        app.MapDevUI();

        Console.WriteLine($"Loaded {transactions.Count} transactions from: {transactionsCsvPath}");
        Console.WriteLine();
        Console.WriteLine("🌐 Available Endpoints:");
        Console.WriteLine("  📊 DevUI: https://localhost:50516/devui");
        Console.WriteLine("      - financial-advisor (Single Agent Baseline)");
        Console.WriteLine("      - multi-agent-crew (Multi-Agent Crew Workflow)");
        Console.WriteLine();

        app.Run();
    }

    private static List<Transaction> LoadTransactions(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Transactions file not found: {filePath}");
        }

        var lines = File.ReadAllLines(filePath);
        var result = new List<Transaction>(capacity: Math.Max(lines.Length - 1, 0));

        for (var i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i]))
            {
                continue;
            }

            var parts = lines[i].Split(',');
            if (parts.Length < 7)
            {
                continue;
            }

            result.Add(new Transaction(
                DateTime.Parse(parts[0], CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal),
                parts[1],
                decimal.Parse(parts[2], CultureInfo.InvariantCulture),
                parts[3],
                parts[4],
                parts[5],
                bool.Parse(parts[6])));
        }

        return result;
    }
}

public class LatestDateProvider
{
    public DateTime Value { get; }
    public LatestDateProvider(DateTime value) => Value = value;
}