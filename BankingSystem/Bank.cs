namespace BankingSystem;

public class Bank
{
    private readonly Dictionary<string, Account> accounts;  // key: accountId
    private readonly Dictionary<string, Payment> payments;  // Key: paymentId
    private readonly PriorityQueue<Payment, (int ExecutionTime, int Sequence)> paymentQueue;
    private int PaymentSequence = 1;
    public Bank()
    {
        accounts = new();
        payments = new();
        paymentQueue = new();
    }
    public bool CreateAccount(int timestamp, string accountId)
    {
        ProcessPayment(timestamp);

        if (accounts.ContainsKey(accountId))
        {
            return false;
        }

        var newHistory = new AccountHistory
        {
            Balance = 0,
            Timestamp = timestamp
        };

        var newAccount = new Account
        {
            CreatedAt = timestamp,
        };

        accounts[accountId] = newAccount;
        var history = accounts[accountId].History;
        history.Add(newHistory);

        return true;
    }

    public int? Deposit(int timestamp, string accountId, int amount)
    {
        ProcessPayment(timestamp);

        if (!accounts.TryGetValue(accountId, out var account) || amount <= 0 || !account.IsActive)
        {
            return null;
        }

        var newBalance = account.Balance + amount;
        var newHistory = new AccountHistory
        {
            Balance = newBalance,
            Timestamp = timestamp
        };

        account.History.Add(newHistory);
        account.Balance = newBalance;

        return newBalance;
    }

    public int? Transfer(int timestamp, string sourceAccountId, string targetAccountId, int amount)
    {
        ProcessPayment(timestamp);

        if (!accounts.TryGetValue(sourceAccountId, out var source)
        || !accounts.TryGetValue(targetAccountId, out var target)
        || sourceAccountId == targetAccountId
        || source.Balance < amount
        || amount <= 0
        || !source.IsActive
        || !target.IsActive)
        {
            return null;
        }

        var targetBalance = target.Balance + amount;
        var sourceTotalOutgoing = source.TotalOutgoing + amount;
        var sourceBalance = source.Balance - amount;

        target.Balance = targetBalance;
        source.TotalOutgoing = sourceTotalOutgoing;
        source.Balance = sourceBalance;

        var targetHistory = new AccountHistory
        {
            Balance = targetBalance,
            Timestamp = timestamp
        };
        var sourceHistory = new AccountHistory
        {
            Balance = sourceBalance,
            Timestamp = timestamp
        };

        target.History.Add(targetHistory);
        source.History.Add(sourceHistory);

        return sourceBalance;

    }

    public List<string> TopSpenders(int timestamp, int n)
    {
        ProcessPayment(timestamp);

        return accounts
        .Where(x => x.Value.IsActive)
        .OrderByDescending(x => x.Value.TotalOutgoing)
        .ThenBy(x => x.Key, StringComparer.Ordinal)
        .Take(n)
        .Select(x => $"{x.Key}({x.Value.TotalOutgoing})")
        .ToList();
    }

    public string? SchedulePayment(int timestamp, string accountId, int amount, int delay)
    {
        ProcessPayment(timestamp);

        if (!accounts.TryGetValue(accountId, out var account) || amount <= 0 || delay <= 0 || !account.IsActive)
        {
            return null;
        }

        var paymentId = $"payment{PaymentSequence}";

        var newPayment = new Payment
        {
            PaymentId = paymentId,
            AccountId = accountId,
            Amount = amount,
            Delay = delay,
            ExecutionTime = timestamp + delay,
            Status = PaymentStatus.Pending
        };


        payments.Add(paymentId, newPayment);
        paymentQueue.Enqueue(newPayment, (newPayment.ExecutionTime, PaymentSequence));
        PaymentSequence++;

        return paymentId;
    }

    public bool CancelPayment(int timestamp, string accountId, string paymentId)
    {
        ProcessPayment(timestamp);

        if (!payments.TryGetValue(paymentId, out var payment)
        || payment.AccountId != accountId
        || payment.Status == PaymentStatus.Canceled
        || payment.Status == PaymentStatus.Processed
        || payment.Status == PaymentStatus.Insufficient)
        {
            return false;
        }

        payment.Status = PaymentStatus.Canceled;
        return true;
    }

    private void ProcessPayment(int timestamp)
    {
        while (paymentQueue.Count > 0)
        {
            var payment = paymentQueue.Peek();

            if (payment.ExecutionTime > timestamp)
            {
                break;
            }

            paymentQueue.Dequeue();

            if (payment.Status == PaymentStatus.Canceled)
            {
                continue;
            }

            var account = accounts[payment.AccountId];

            if (account.Balance < payment.Amount)
            {
                payment.Status = PaymentStatus.Insufficient;
                continue;
            }

            var newBalance = account.Balance - payment.Amount;
            var newHistory = new AccountHistory
            {
                Balance = newBalance,
                Timestamp = payment.ExecutionTime
            };
            account.History.Add(newHistory);

            account.Balance = newBalance;
            account.TotalOutgoing += payment.Amount;
            payment.Status = PaymentStatus.Processed;
        }
    }

    public bool MergeAccounts(int timestamp, string accountId1, string accountId2)
    {
        ProcessPayment(timestamp);

        if (!accounts.TryGetValue(accountId2, out var sourceAccount)
        || !accounts.TryGetValue(accountId1, out var targetAccount)
        || accountId1 == accountId2
        || !sourceAccount.IsActive
        || !targetAccount.IsActive)
        {
            return false;
        }

        var newTargetBalance = targetAccount.Balance + sourceAccount.Balance;
        var newTargetTotalOutgoing = targetAccount.TotalOutgoing + sourceAccount.TotalOutgoing;
        targetAccount.Balance = newTargetBalance;
        targetAccount.TotalOutgoing = newTargetTotalOutgoing;

        var newTargetHistory = new AccountHistory
        {
            Balance = newTargetBalance,
            Timestamp = timestamp
        };
        targetAccount.History.Add(newTargetHistory);

        foreach (var payment in payments)
        {
            if (payment.Value.AccountId == accountId2 && payment.Value.Status == PaymentStatus.Pending)
            {
                payment.Value.AccountId = accountId1;
            }
        }

        var newSourceHistory = new AccountHistory
        {
            Balance = 0,
            Timestamp = timestamp
        };

        sourceAccount.History.Add(newSourceHistory);

        sourceAccount.IsActive = false;
        sourceAccount.ClosedAt = timestamp;

        return true;
    }

    public int? GetBalance(int timestamp, string accountId, int timeAt)
    {
        ProcessPayment(timestamp);

        if (!accounts.TryGetValue(accountId, out var account)
        || account.CreatedAt > timeAt
        || (!account.IsActive && account.ClosedAt <= timeAt))
        {
            return null;
        }

        var history = account.History;

        var left = 0;
        var right = history.Count - 1;

        while (left <= right)
        {
            var mid = left + (right - left) / 2;
            var time = history[mid].Timestamp;

            if (timeAt < time)
            {
                right = mid - 1;
            }
            else
            {
                left = mid + 1;
            }
        }

        var result = history[right].Balance;

        return result;


    }
}