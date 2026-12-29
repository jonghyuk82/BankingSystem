using System;
using System.Collections.Generic;
using Xunit;

public class Level2Tests
{
    private static dynamic NewBank(params string[] ids)
    {
        dynamic bank = Activator.CreateInstance(Type.GetType("BankingSystem.Bank, BankingSystem", true));
        for (int i = 0; i < ids.Length; i++)
            bank.CreateAccount(i + 1, ids[i]);
        return bank;
    }

    private static void Check(object instance, int timestamp, int n, params string[] expected)
    {
        dynamic bank = instance;
        List<string> actual = bank.TopSpenders(timestamp, n);
        Assert.Equal<string>(expected, actual);
    }

    [Fact]
    public void EmptyBankReturnsEmptyList() => Check(NewBank(), 1, 3);

    [Fact]
    public void DepositsDoNotCountAndLargeLimitIncludesEveryone()
    {
        var bank = NewBank("a", "B", "A");
        bank.Deposit(4, "a", 100);
        Check(bank, 5, 5, "A(0)", "B(0)", "a(0)");
    }

    [Fact]
    public void OnlySenderGetsCreditEvenWhenBalanceReachesZero()
    {
        var bank = NewBank("A", "B");
        bank.Deposit(3, "B", 50);
        bank.Transfer(4, "B", "A", 50);
        Check(bank, 5, 2, "B(50)", "A(0)");
    }

    [Fact]
    public void TotalsAccumulateAcrossRecipientsAndQueries()
    {
        var bank = NewBank("A", "B", "C");
        bank.Deposit(4, "C", 100);
        bank.Transfer(5, "C", "A", 40);
        Check(bank, 6, 1, "C(40)");
        bank.Transfer(7, "C", "B", 20);
        bank.Transfer(8, "A", "C", 30);
        Check(bank, 9, 2, "C(60)", "A(30)");
    }

    [Fact]
    public void SortsNumericTotalsThenOrdinalIdsBeforeTruncating()
    {
        var bank = NewBank("B", "A", "C");
        bank.Deposit(4, "C", 20);
        bank.Transfer(5, "C", "A", 10);
        bank.Transfer(6, "A", "B", 9);
        bank.Transfer(7, "B", "C", 9);
        Check(bank, 8, 2, "C(10)", "A(9)");
    }

    [Fact]
    public void FailedTransfersDoNotAffectRanking()
    {
        var bank = NewBank("A", "B");
        bank.Deposit(3, "A", 10);
        bank.Transfer(4, "A", "B", 3);
        bank.Transfer(5, "A", "A", 2);
        bank.Transfer(6, "A", "X", 1);
        bank.Transfer(7, "X", "B", 1);
        bank.Transfer(8, "A", "B", 8);
        bank.Transfer(9, "A", "B", -1);
        bank.Transfer(10, "A", "B", 0);
        Check(bank, 11, 3, "A(3)", "B(0)");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NonPositiveLimitReturnsEmptyList(int n) => Check(NewBank("A"), 2, n);
}
