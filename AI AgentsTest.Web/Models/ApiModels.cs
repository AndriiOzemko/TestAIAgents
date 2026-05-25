namespace AI_AgentsTest.Web.Models;

public class QueryRequest
{
    public string Query { get; set; } = string.Empty;
    public string? ConversationId { get; set; }
}

public class QueryResponse
{
    public string Answer { get; set; } = string.Empty;
    public TraceInfo Trace { get; set; } = new();
}

public class TraceInfo
{
    public List<AgentCall> AgentCalls { get; set; } = new();
    public List<ToolCall> ToolCalls { get; set; } = new();
    public long LatencyMs { get; set; }
    public int TotalTokens { get; set; }
    public int PromptTokens { get; set; }
    public int CompletionTokens { get; set; }
    public decimal CostUsd { get; set; }
    public Dictionary<string, decimal> CostBreakdownByAgent { get; set; } = new();
}

public class AgentCall
{
    public string AgentName { get; set; } = string.Empty;
    public long LatencyMs { get; set; }
    public int Tokens { get; set; }
    public decimal Cost { get; set; }
    public DateTime Timestamp { get; set; }
}

public class ToolCall
{
    public string ToolName { get; set; } = string.Empty;
    public string? Parameters { get; set; }
    public string? Result { get; set; }
    public long LatencyMs { get; set; }
    public DateTime Timestamp { get; set; }
}
