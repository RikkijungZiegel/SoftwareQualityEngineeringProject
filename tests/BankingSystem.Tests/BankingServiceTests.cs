using BankingSystem.Domain;
using BankingSystem.Repository;
using BankingSystem.Service;

namespace BankingSystem.Tests;

public sealed class BankingServiceTests
{
    [Fact]
    public void OpenAccount_SavesActiveAccountWithInitialBalance()
    {
        var repository = new InMemoryAccountRepository();
        var service = new BankingService(repository);

        var account = service.OpenAccount("12345678", "Max Mustermann", 15_000);

        Assert.Same(account, repository.FindById(account.AccountId));
        Assert.Equal(AccountStatus.ACTIVE, account.Status);
        Assert.Equal(15_000, account.BalanceInCents);
    }

    [Fact]
    public void OpenAccount_RejectsDuplicateId()
    {
        var repository = new InMemoryAccountRepository();
        var service = new BankingService(repository);
        service.OpenAccount("12345678", "Max Mustermann", 0);

        Assert.Throws<DuplicateAccountIdException>(() =>
            service.OpenAccount("12345678", "Ada Lovelace", 100));
    }

    [Fact]
    public void GetAccountDetails_ReturnsAccountAndRejectsMissingId()
    {
        var repository = new InMemoryAccountRepository();
        var service = new BankingService(repository);
        var account = service.OpenAccount("12345678", "Max Mustermann", 1_000);

        Assert.Same(account, service.GetAccountDetails("12345678"));
        Assert.Throws<AccountNotFoundException>(() =>
            service.GetAccountDetails("99999999"));
    }

    [Fact]
    public void CoreOperations_DelegateToAccountAndUpdateRepository()
    {
        var repository = new InMemoryAccountRepository();
        var service = new BankingService(repository);
        service.OpenAccount("12345678", "Max Mustermann", 10_000);

        service.Deposit("12345678", 5_000);
        service.SetOverdraftLimit("12345678", 1_000);
        service.Withdraw("12345678", 16_000);

        var account = service.GetAccountDetails("12345678");
        Assert.Equal(-1_000, account.BalanceInCents);
        Assert.Equal(1_000, account.OverdraftLimitInCents);
    }

    [Fact]
    public void CloseAccount_RemainsStoredAsClosed()
    {
        var repository = new InMemoryAccountRepository();
        var service = new BankingService(repository);
        var account = service.OpenAccount("12345678", "Max Mustermann", 0);

        service.CloseAccount("12345678");

        Assert.Equal(AccountStatus.CLOSED, account.Status);
        Assert.Same(account, repository.FindById(account.AccountId));
    }
}
