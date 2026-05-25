namespace AI_AgentsTest.ApiService.Models;

/// <summary>
/// Represents a financial transaction from the user's account
/// </summary>
public class Transaction
{
    public DateTime Date { get; set; }
    public string Merchant { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string Category { get; set; } = string.Empty;
    public string Account { get; set; } = string.Empty;
    public bool Recurring { get; set; }
}
