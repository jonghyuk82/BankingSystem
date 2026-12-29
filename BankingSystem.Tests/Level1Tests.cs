using System;
using Xunit;

public class Level1Tests
{
    private static dynamic NewBank()
    {
        var type = Type.GetType("BankingSystem.Bank, BankingSystem");
        Assert.True(type?.IsPublic == true, "Define public class Bank in namespace BankingSystem.");
        return Activator.CreateInstance(type);
    }

    [Fact]
    public void CreateAccountRejectsDuplicates()
    {
        var bank = NewBank();
        Assert.True((bool)bank.CreateAccount(1, "A"));
        Assert.False((bool)bank.CreateAccount(2, "A"));
    }

    [Fact]
    public void CreateAccountDistinguishesCaseAndInstances()
    {
        var bank = NewBank();
        Assert.True((bool)bank.CreateAccount(1, "A"));
        Assert.True((bool)bank.CreateAccount(2, "a"));
        Assert.True((bool)NewBank().CreateAccount(1, "A"));
    }

    [Fact]
    public void DepositStartsFromZeroAndDuplicateCreationPreservesBalance()
    {
        var bank = NewBank();
        bank.CreateAccount(1, "A");
        Assert.Equal(40, (int?)bank.Deposit(2, "A", 40));
        Assert.False((bool)bank.CreateAccount(3, "A"));
        Assert.Equal(55, (int?)bank.Deposit(4, "A", 15));
    }

    [Fact]
    public void InvalidDepositNeverCreatesOrChangesAccount()
    {
        var bank = NewBank();
        Assert.Null((int?)bank.Deposit(1, "A", 5));
        Assert.True((bool)bank.CreateAccount(2, "A"));
        Assert.Null((int?)bank.Deposit(3, "A", 0));
        Assert.Null((int?)bank.Deposit(4, "A", -2));
        Assert.Equal(1, (int?)bank.Deposit(5, "A", 1));
    }

    private static dynamic FundedBank()
    {
        var bank = NewBank();
        bank.CreateAccount(1, "A");
        bank.CreateAccount(2, "B");
        bank.Deposit(3, "A", 100);
        bank.Deposit(4, "B", 10);
        return bank;
    }

    [Fact]
    public void TransferReturnsSenderBalanceAndCreditsRecipient()
    {
        var bank = FundedBank();
        Assert.Equal(60, (int?)bank.Transfer(5, "A", "B", 40));
        Assert.Equal(51, (int?)bank.Deposit(6, "B", 1));
        Assert.Equal(61, (int?)bank.Deposit(7, "A", 1));
    }

    [Fact]
    public void TransferAllowsExactBalanceButRejectsOverdraft()
    {
        var bank = FundedBank();
        Assert.Equal(0, (int?)bank.Transfer(5, "A", "B", 100));
        Assert.Null((int?)bank.Transfer(6, "A", "B", 1));
        Assert.Equal(0, (int?)bank.Transfer(7, "B", "A", 110));
    }

    [Theory]
    [InlineData("A", "A", 1)]
    [InlineData("X", "B", 1)]
    [InlineData("A", "X", 1)]
    [InlineData("A", "B", 0)]
    [InlineData("A", "B", -1)]
    [InlineData("A", "B", 101)]
    public void FailedTransferLeavesBothBalancesIntact(string source, string target, int amount)
    {
        var bank = FundedBank();
        Assert.Null((int?)bank.Transfer(5, source, target, amount));
        Assert.Equal(101, (int?)bank.Deposit(6, "A", 1));
        Assert.Equal(11, (int?)bank.Deposit(7, "B", 1));
        Assert.True((bool)bank.CreateAccount(8, "X"));
    }
}
