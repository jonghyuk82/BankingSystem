# Banking System

An in-memory banking system built in C# for coding interview practice. Four cumulative levels take the same `Bank` class from basic transfers to scheduled payments, account merging, and historical balance queries.

The library targets **.NET 8**. Each bank instance holds its own state in memory and processes requests sequentially in increasing timestamp order.

## Run the tests

Install the .NET 8 runtime and a .NET SDK compatible with [global.json](global.json). The SDK selection starts at 10.0.400 and allows later .NET 10.0 feature bands.

```sh
git clone https://github.com/jonghyuk82/BankingSystem.git
cd BankingSystem
dotnet test BankingSystem.sln
```

All **40 xUnit test cases** passed in the latest local run.

| Level | Operations | Tests |
| --- | --- | ---: |
| 1 · Accounts and transfers | `CreateAccount`, `Deposit`, `Transfer` | [12](BankingSystem.Tests/Level1Tests.cs) |
| 2 · Spending rankings | `TopSpenders` | [8](BankingSystem.Tests/Level2Tests.cs) |
| 3 · Scheduled payments | `SchedulePayment`, `CancelPayment` | [8](BankingSystem.Tests/Level3Tests.cs) |
| 4 · Merging and history | `MergeAccounts`, `GetBalance` | [12](BankingSystem.Tests/Level4Tests.cs) |

## Example

The first argument of every operation is the request timestamp. In this example, B schedules a payment due at time 9. A takes it over when the two accounts merge at time 6.

```csharp
using BankingSystem;

var bank = new Bank();
bank.CreateAccount(1, "A");
bank.CreateAccount(2, "B");
bank.Deposit(3, "A", 100);
bank.Transfer(4, "A", "B", 30);        // A has 70, B has 30
bank.SchedulePayment(5, "B", 20, 4);   // "payment1", due at time 9
bank.MergeAccounts(6, "A", "B");       // A has 100 and inherits payment1

bank.GetBalance(12, "A", 8);           // 100
bank.GetBalance(13, "A", 9);           // 80
bank.GetBalance(14, "B", 5);           // 30
bank.GetBalance(15, "B", 6);           // null
bank.TopSpenders(16, 1);               // ["A(50)"]
```

The request at time 12 processes the overdue payment and records it at time 9. A's outgoing total includes the transfer of 30 and the payment of 20. The merge itself adds no spending.

## Design

- **Accounts.** [Bank](BankingSystem/Bank.cs) indexes [accounts](BankingSystem/Account.cs) by case-sensitive ID. A merge combines balances and spending, reassigns pending payments, and retires the source ID. Retired accounts retain their history and cannot be recreated.
- **Rankings.** Active accounts are ordered by outgoing amount, highest first. Ties use ordinal account ID order. Only successful outgoing transfers and payments count.
- **Payments.** A dictionary and a priority queue reference the same [payment](BankingSystem/Payment.cs) objects. The queue orders payments by due time, then creation sequence. Every request processes due payments first. Cancellation marks a payment so the queue can skip it later. A payment that lacks funds at its due time is skipped permanently.
- **History.** Each balance change appends a [snapshot](BankingSystem/AccountHistory.cs). Binary search finds the last snapshot at or before the requested time, including the final change when several events share a timestamp. A query outside the account's lifetime returns `null`.

## Complexity

Let **N** be the number of accounts including retired ones, **P** the number of payments ever scheduled, **Q** the queue size, and **H** the number of snapshots for the queried account. The table assumes average-case dictionary access, amortized collection growth, and bounded ID lengths.

| Operation | Time | Auxiliary space |
| --- | --- | --- |
| CreateAccount, Deposit, Transfer | O(1) | O(1) |
| TopSpenders | O(N log N) full-sort estimate | O(N) |
| SchedulePayment | O(log(Q + 2)) | O(1) |
| CancelPayment | O(1) | O(1) |
| MergeAccounts | O(P + 1) | O(1) |
| GetBalance | O(log(H + 1)) for an existing account | O(1) |

Every request also pays **O(1 + K log(Q + 1))** to remove **K** due queue entries, including cancellations. Each entry leaves the queue at most once.

Total retained space is **O(N + P + S)**, where **S** counts snapshots across all accounts. The payment dictionary keeps completed and canceled payments, so a merge scans all scheduled payments to find those still pending for the source account.
