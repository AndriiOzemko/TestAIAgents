namespace AI_AgentsTest.ApiService.Models;

/// <summary>
/// Request model for user financial queries
/// </summary>
public class QueryRequest
{
    public string Query { get; set; } = string.Empty;
    public string? ConversationId { get; set; }
}
