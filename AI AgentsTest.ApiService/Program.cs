using AI_AgentsTest.ApiService.Services;
using AI_AgentsTest.ApiService.Tools;
using AI_AgentsTest.ApiService.Agents;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddProblemDetails();
builder.Services.AddControllers();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// CORS for Blazor WebAssembly
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowBlazorWasm", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Configuration
var openAiApiKey = builder.Configuration["OpenAI:ApiKey"] ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY");
var openAiModel = builder.Configuration["OpenAI:Model"] ?? "gpt-4o";

if (string.IsNullOrEmpty(openAiApiKey))
{
    throw new InvalidOperationException("OpenAI API key is not configured. Set 'OpenAI:ApiKey' in appsettings.json or OPENAI_API_KEY environment variable.");
}

// Register TransactionService
builder.Services.AddSingleton<TransactionService>();

// Register FinancialDataTools
builder.Services.AddSingleton<FinancialDataTools>();

// Register ChatClient directly from OpenAI
builder.Services.AddSingleton(sp =>
{
    var openAiClient = new OpenAI.OpenAIClient(openAiApiKey);
    return openAiClient.GetChatClient(openAiModel);
});

// Register AIAgent built on top of the chat client with invocable tools
builder.Services.AddSingleton<AIAgent>(sp =>
{
    var chatClient = sp.GetRequiredService<OpenAI.Chat.ChatClient>().AsIChatClient();
    var tools = sp.GetRequiredService<FinancialDataTools>();
    var loggerFactory = sp.GetRequiredService<ILoggerFactory>();

    var agentTools = new List<AITool>
    {
        AIFunctionFactory.Create(tools.GetTransactionsByCategory),
        AIFunctionFactory.Create(tools.GetTransactionsByDateRange),
        AIFunctionFactory.Create(tools.GetTopMerchants),
        AIFunctionFactory.Create(tools.GetRecurringTransactions),
        AIFunctionFactory.Create(tools.GetSummaryStatistics),
        AIFunctionFactory.Create(tools.GetSpendingByTimeOfDay),
        AIFunctionFactory.Create(tools.ComparePeriods)
    };

    return chatClient.AsAIAgent(
        "BaselineAgent",
        "Ти — Personal Finance Coach. Використовуй tools для точних чисел.",
        "Single-agent baseline for personal finance queries",
        agentTools,
        loggerFactory,
        sp);
});

// Register agents
builder.Services.AddSingleton<BaselineAgent>();
builder.Services.AddSingleton<RouterAgent>();
builder.Services.AddSingleton<DataAnalystAgent>();
builder.Services.AddSingleton<FinanceCoachAgent>();
builder.Services.AddSingleton<SafetyAgent>();
builder.Services.AddSingleton<MultiAgentCrew>();

var app = builder.Build();

// Load transaction data on startup
var csvFilePath = Path.Combine(AppContext.BaseDirectory, "data", "transactions.csv");
var transactionService = app.Services.GetRequiredService<TransactionService>();

try
{
    await transactionService.LoadTransactionsAsync(csvFilePath);
    app.Logger.LogInformation("Loaded transaction data from {Path}", csvFilePath);
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "Could not load transaction data from {Path}. API will work but with no data.", csvFilePath);
}

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("AllowBlazorWasm");

app.MapControllers();
app.MapDefaultEndpoints();

app.MapGet("/", () => "Personal Finance Coach API is running. Use /api/finance/query-single or /api/finance/query-multi");

app.Run();
