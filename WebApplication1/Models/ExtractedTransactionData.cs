namespace WebApplication1.Models
{
    public class ExtractedTransactionData
    {
        public string UserQuestion { get; set; }

        public string ExtractedDataJson { get; set; }

        public List<Transaction> Transactions { get; set; }
    }
}
