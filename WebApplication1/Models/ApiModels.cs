namespace WebApplication1.Models;

public class QueryRequest
{
    public string Query { get; set; } = string.Empty;
}

public class QueryResponse
{
    public string Answer { get; set; } = string.Empty;
    public TraceInfo Trace { get; set; } = new();
}

public class TraceInfo
{
    public long LatencyMs { get; set; }
    public int TotalTokens { get; set; }
    public int PromptTokens { get; set; }
    public int CompletionTokens { get; set; }
    public decimal CostUsd { get; set; }
    public List<AgentCall> AgentCalls { get; set; } = [];
    public List<ToolCall> ToolCalls { get; set; } = [];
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
