using System;
using System.Collections.Generic;
using Xunit;

public class Level3Tests
{
    private static dynamic FundedBank()
    {
        dynamic bank = Activator.CreateInstance(Type.GetType("BankingSystem.Bank, BankingSystem", true));
        bank.CreateAccount(1, "A");
        bank.CreateAccount(2, "B");
        bank.Deposit(3, "A", 100);
        return bank;
    }

    [Fact]
    public void InvalidRequestsDoNotConsumeIds()
    {
        var bank = FundedBank();
        Assert.Null((string)bank.SchedulePayment(4, "X", 1, 20));
        Assert.Null((string)bank.SchedulePayment(5, "A", 0, 20));
        Assert.Null((string)bank.SchedulePayment(6, "A", -1, 20));
        Assert.Null((string)bank.SchedulePayment(7, "A", 1, 0));
        Assert.Null((string)bank.SchedulePayment(8, "A", 1, -1));
        Assert.Equal("payment1", (string)bank.SchedulePayment(9, "B", 50, 20));
        Assert.Equal("payment2", (string)bank.SchedulePayment(10, "A", 50, 20));
    }

    [Fact]
    public void ChargesExactlyOnceBeforeTransferAtDueTime()
    {
        var bank = FundedBank();
        bank.SchedulePayment(4, "A", 60, 5);
        Assert.Equal(101, (int?)bank.Deposit(8, "A", 1));
        Assert.Null((int?)bank.Transfer(9, "A", "B", 42));
        Assert.Equal(42, (int?)bank.Deposit(10, "A", 1));
    }

    [Fact]
    public void DepositAtDueTimeCannotRescueSkippedPayment()
    {
        var bank = FundedBank();
        bank.SchedulePayment(4, "A", 110, 2);
        Assert.Equal(120, (int?)bank.Deposit(6, "A", 20));
        Assert.False((bool)bank.CancelPayment(7, "A", "payment1"));
        Assert.Equal(121, (int?)bank.Deposit(8, "A", 1));
        Assert.Equal(new[] { "A(0)" }, (List<string>)bank.TopSpenders(9, 1));
    }

    [Fact]
    public void FundsCanArriveBeforeDueTime()
    {
        var bank = FundedBank();
        bank.SchedulePayment(4, "B", 50, 3);
        bank.Transfer(5, "A", "B", 50);
        Assert.Equal(new[] { "A(50)", "B(50)" }, (List<string>)bank.TopSpenders(7, 2));
        Assert.Equal(1, (int?)bank.Deposit(8, "B", 1));
    }

    [Fact]
    public void EarlierDueTimeWinsEvenIfScheduledLater()
    {
        var bank = FundedBank();
        bank.SchedulePayment(4, "A", 80, 10);
        bank.SchedulePayment(5, "A", 40, 2);
        Assert.Equal(61, (int?)bank.Deposit(20, "A", 1));
    }

    [Fact]
    public void SameDueTimeUsesCreationOrderAndContinuesAfterSkip()
    {
        var bank = FundedBank();
        bank.SchedulePayment(4, "A", 70, 6);
        bank.SchedulePayment(5, "A", 60, 5);
        bank.SchedulePayment(6, "A", 20, 4);
        Assert.Equal(new[] { "A(90)" }, (List<string>)bank.TopSpenders(10, 1));
    }

    [Fact]
    public void OnlyOwnerCanCancelOnce()
    {
        var bank = FundedBank();
        bank.SchedulePayment(4, "A", 70, 10);
        Assert.False((bool)bank.CancelPayment(5, "B", "payment1"));
        Assert.False((bool)bank.CancelPayment(6, "A", "payment99"));
        Assert.True((bool)bank.CancelPayment(7, "A", "payment1"));
        Assert.False((bool)bank.CancelPayment(8, "A", "payment1"));
        Assert.Equal("payment2", (string)bank.SchedulePayment(9, "A", 10, 20));
        Assert.Equal(101, (int?)bank.Deposit(15, "A", 1));
        Assert.Equal(new[] { "A(0)" }, (List<string>)bank.TopSpenders(16, 1));
    }

    [Fact]
    public void CancellationAtDueTimeIsTooLate()
    {
        var bank = FundedBank();
        bank.SchedulePayment(4, "A", 30, 2);
        Assert.False((bool)bank.CancelPayment(6, "A", "payment1"));
        Assert.Equal(71, (int?)bank.Deposit(7, "A", 1));
    }
}
