using System.Collections.Generic;
using BankingSystem;
using Xunit;

public class Level4Tests
{
    private static dynamic FundedBank()
    {
        var bank = new Bank();
        bank.CreateAccount(1, "A");
        bank.CreateAccount(2, "B");
        bank.Deposit(3, "A", 100);
        bank.Deposit(4, "B", 50);
        return bank;
    }

    [Fact]
    public void RetiredAccountCannotBeMergedAgain()
    {
        var b = FundedBank();
        b.MergeAccounts(5, "A", "B");
        Assert.False((bool)b.MergeAccounts(6, "A", "B"));
        Assert.Equal(151, (int?)b.Deposit(7, "A", 1));
    }

    [Fact]
    public void RetiredAccountCannotReceiveMerge()
    {
        var b = FundedBank();
        b.MergeAccounts(5, "A", "B");
        Assert.False((bool)b.MergeAccounts(6, "B", "A"));
    }

    [Fact]
    public void RetiredAccountCannotSchedulePayment()
    {
        var b = FundedBank();
        b.MergeAccounts(5, "A", "B");
        Assert.Null((string)b.SchedulePayment(6, "B", 10, 5));
        Assert.Equal("payment1", (string)b.SchedulePayment(7, "A", 10, 5));
    }

    [Fact]
    public void InvalidMergesPreserveAccounts()
    {
        var b = FundedBank();
        Assert.False((bool)b.MergeAccounts(5, "A", "A"));
        Assert.False((bool)b.MergeAccounts(6, "X", "B"));
        Assert.False((bool)b.MergeAccounts(7, "A", "X"));
        Assert.Equal(101, (int?)b.Deposit(8, "A", 1));
        Assert.Equal(51, (int?)b.Deposit(9, "B", 1));
    }

    [Fact]
    public void CombinesBalancesAndSpendingAndRetiresId()
    {
        var b = FundedBank();
        b.Transfer(5, "A", "B", 20);
        b.Transfer(6, "B", "A", 10);
        Assert.True((bool)b.MergeAccounts(7, "A", "B"));
        Assert.Null((int?)b.Deposit(8, "B", 5));
        Assert.False((bool)b.CreateAccount(9, "B"));
        Assert.Equal(151, (int?)b.Deposit(10, "A", 1));
        Assert.Equal(new[] { "A(30)" }, (List<string>)b.TopSpenders(11, 2));
    }

    [Fact]
    public void OnlySurvivorCanCancelInheritedPayment()
    {
        var b = FundedBank();
        b.SchedulePayment(5, "B", 30, 5);
        b.MergeAccounts(6, "A", "B");
        Assert.False((bool)b.CancelPayment(7, "B", "payment1"));
        Assert.True((bool)b.CancelPayment(8, "A", "payment1"));
        Assert.Equal(151, (int?)b.Deposit(10, "A", 1));
    }

    [Fact]
    public void DuePaymentPrecedesMerge()
    {
        var b = FundedBank();
        b.SchedulePayment(5, "B", 80, 2);
        b.MergeAccounts(7, "A", "B");
        Assert.Equal(151, (int?)b.Deposit(8, "A", 1));
    }

    [Fact]
    public void PendingPaymentFollowsChainedMerges()
    {
        var b = FundedBank();
        b.SchedulePayment(5, "B", 80, 5);
        b.CreateAccount(6, "C");
        b.MergeAccounts(7, "A", "B");
        b.MergeAccounts(8, "C", "A");
        Assert.Equal(new[] { "C(80)" }, (List<string>)b.TopSpenders(10, 3));
        Assert.Equal(71, (int?)b.Deposit(11, "C", 1));
    }

    [Fact]
    public void HistoryIncludesCreationAndBothSidesOfTransfer()
    {
        var b = FundedBank();
        b.Transfer(5, "A", "B", 30);
        Assert.Null((int?)b.GetBalance(6, "B", 1));
        Assert.Equal(0, (int?)b.GetBalance(7, "B", 2));
        Assert.Equal(100, (int?)b.GetBalance(8, "A", 4));
        Assert.Equal(70, (int?)b.GetBalance(9, "A", 5));
        Assert.Equal(80, (int?)b.GetBalance(10, "B", 5));
        Assert.Null((int?)b.GetBalance(11, "X", 11));
    }

    [Fact]
    public void MergePreservesEarlierBalances()
    {
        var b = FundedBank();
        b.MergeAccounts(5, "A", "B");
        Assert.Equal(50, (int?)b.GetBalance(6, "B", 4));
        Assert.Null((int?)b.GetBalance(7, "B", 5));
        Assert.Equal(100, (int?)b.GetBalance(8, "A", 4));
        Assert.Equal(150, (int?)b.GetBalance(9, "A", 5));
    }

    [Fact]
    public void HistoryUsesDueTimeBetweenRequests()
    {
        var b = FundedBank();
        b.SchedulePayment(5, "A", 30, 3);
        Assert.Equal(70, (int?)b.GetBalance(12, "A", 8));
        Assert.Equal(100, (int?)b.GetBalance(13, "A", 7));
        Assert.Equal(70, (int?)b.GetBalance(14, "A", 14));
    }

    [Fact]
    public void HistoryReflectsEndOfTimestamp()
    {
        var b = FundedBank();
        b.SchedulePayment(5, "A", 30, 3);
        b.Deposit(8, "A", 10);
        Assert.Equal(80, (int?)b.GetBalance(9, "A", 8));
    }
}
