namespace AI_AgentsTest.ApiService.Models;

/// <summary>
/// Enumerates user query intents for routing
/// </summary>
public enum QueryIntent
{
    Statistics,      // Factual data queries: "How much did I spend on coffee?"
    Advice,          // Savings recommendations: "Where can I save money?"
    Analysis,        // Multi-step analysis: "Compare this year vs last year"
    Fraud,           // Suspicious transaction checks
    OutOfScope       // Questions outside system capabilities
}

/// <summary>
/// Result of query intent classification
/// </summary>
public class IntentClassification
{
    public QueryIntent Intent { get; set; }
    public string Explanation { get; set; } = string.Empty;
    public double Confidence { get; set; }
}
