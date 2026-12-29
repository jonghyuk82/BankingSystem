namespace BankingSystem;

public class Payment
{
    public string PaymentId { get; set; } = string.Empty;
    public string AccountId { get; set; } = string.Empty;
    public int Amount { get; set; }
    public int Delay { get; set; }
    public int ExecutionTime { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
}
