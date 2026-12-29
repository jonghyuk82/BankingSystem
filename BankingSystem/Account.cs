namespace BankingSystem
{
    public class Account
    {
        public int Balance { get; set; }
        public int TotalOutgoing { get; set; }
        public bool IsActive { get; set; } = true;
        public int CreatedAt { get; set; }
        public int ClosedAt { get; set; }

        public List<AccountHistory> History { get; set; } = new();
    }
}