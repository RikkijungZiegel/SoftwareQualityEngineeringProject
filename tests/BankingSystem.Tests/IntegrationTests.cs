using BankingSystem.Domain;
using BankingSystem.Repository;
using BankingSystem.Service;

namespace BankingSystem.Tests;

/// <summary>The services, the domain and the real in-memory repository working together.</summary>
public sealed class IntegrationTests
{
    private readonly InMemoryAccountRepository _repository = new();
    private readonly BankingService _banking;

    public IntegrationTests()
    {
        _banking = new BankingService(_repository, new SequentialAccountIdGenerator());
    }

    /// <summary>One sequence on purpose: each step depends on the state the step before it left behind.</summary>
    [Fact]
    [Trait("TC", "TC-22")]
    public void AccountLifecycle_FromOpeningThroughOverdraftToClosure_EnforcesEveryRuleOnTheWay()
    {
        var id = _banking.OpenAccount("Max Mustermann", 0);

        _banking.SetOverdraftLimit(id, 50_000);
        _banking.Withdraw(id, 30_000);
        Assert.Equal(-30_000, _banking.GetAccountDetails(id).BalanceInCents);

        Assert.Throws<InvalidAmountException>(() => _banking.SetOverdraftLimit(id, 20_000));
        Assert.Equal(50_000, _banking.GetAccountDetails(id).OverdraftLimitInCents);

        Assert.Throws<AccountNotEmptyException>(() => _banking.CloseAccount(id));
        Assert.Equal(AccountStatus.ACTIVE, _banking.GetAccountDetails(id).Status);

        _banking.Deposit(id, 30_000);
        _banking.SetOverdraftLimit(id, 20_000);
        Assert.Equal(20_000, _banking.GetAccountDetails(id).OverdraftLimitInCents);

        _banking.CloseAccount(id);
        Assert.Equal(AccountStatus.CLOSED, _banking.GetAccountDetails(id).Status);

        Assert.Throws<AccountClosedException>(() => _banking.Deposit(id, 1));
        Assert.Throws<AccountClosedException>(() => _banking.Withdraw(id, 1));
        Assert.Equal(0, _banking.GetAccountDetails(id).BalanceInCents);
    }
}
