using BankingSystem.Domain;
using BankingSystem.Service;

namespace BankingSystem.Tests;

public sealed class BalanceSummaryTests
{
    [Fact]
    [Trait("TC", "TC-11")]
    public void Of_AccountsInAnyOrder_ListsThemByAscendingIdentity()
    {
        var summary = BalanceSummary.Of(
        [
            CreateAccount("00000010"),
            CreateAccount("00000002"),
            CreateAccount("99999999"),
            CreateAccount("00000001")
        ]);

        Assert.Equal(
            ["00000001", "00000002", "00000010", "99999999"],
            summary.Accounts.Select(account => account.Id.Value));
    }

    [Theory]
    [Trait("TC", "TC-11")]
    [InlineData(new long[] { 10_000 }, 10_000)]
    [InlineData(new long[] { 10_000, 20_000 }, 30_000)]
    [InlineData(new long[] { 10_000, 20_000, -5_000 }, 25_000)]
    [InlineData(new long[] { 10_000, -10_000 }, 0)]
    [InlineData(new long[] { -5_000 }, -5_000)]
    public void Of_OneOrMoreAccounts_TotalsTheirBalances(long[] balances, long expectedTotal)
    {
        var accounts = balances.Select((balance, index) => CreateAccount($"0000000{index + 1}", balance));

        Assert.Equal(expectedTotal, BalanceSummary.Of(accounts).TotalInCents);
    }

    [Fact]
    [Trait("TC", "TC-12")]
    public void Of_NoAccounts_ListsNone()
    {
        Assert.Empty(BalanceSummary.Of([]).Accounts);
    }

    [Fact]
    [Trait("TC", "TC-12")]
    public void Of_NoAccounts_TotalsZero()
    {
        Assert.Equal(0, BalanceSummary.Of([]).TotalInCents);
    }

    /// <summary>A negative balance is reached as a clerk would: by agreeing a limit and overdrawing.</summary>
    private static Account CreateAccount(string id, long balance = 0)
    {
        var account = new Account(new AccountId(id), "Max Mustermann", Math.Max(balance, 0));
        if (balance < 0)
        {
            account.SetOverdraftLimit(-balance);
            account.Withdraw(-balance);
        }

        return account;
    }
}
