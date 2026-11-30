using BankingSystem.Domain;
using BankingSystem.Repository;

namespace BankingSystem.Tests;

public sealed class InMemoryAccountRepositoryTests
{
    [Fact]
    public void SaveAndFindById_ReturnsSavedAccount()
    {
        var repository = new InMemoryAccountRepository();
        var account = CreateAccount("12345678", "Max Mustermann");

        repository.Save(account);

        Assert.Same(account, repository.FindById(account.AccountId));
        Assert.True(repository.ExistsById(account.AccountId));
    }

    [Fact]
    public void FindByIdAndExistsById_ReportMissingAccount()
    {
        var repository = new InMemoryAccountRepository();
        var accountId = new AccountId("12345678");

        Assert.Null(repository.FindById(accountId));
        Assert.False(repository.ExistsById(accountId));
    }

    [Fact]
    public void FindByCustomerName_IsCaseInsensitiveAndReturnsAllMatchingAccounts()
    {
        var repository = new InMemoryAccountRepository();
        var firstAccount = CreateAccount("11111111", "Max Mustermann");
        var secondAccount = CreateAccount("22222222", "MAX MUSTERMANN");
        repository.Save(firstAccount);
        repository.Save(secondAccount);
        repository.Save(CreateAccount("33333333", "Ada Lovelace"));

        var matches = repository.FindByCustomerName("mAx MuStErMaNn");

        Assert.Equal(2, matches.Count);
        Assert.Contains(firstAccount, matches);
        Assert.Contains(secondAccount, matches);
    }

    [Fact]
    public void FindAll_ReturnsEveryAccount()
    {
        var repository = new InMemoryAccountRepository();
        repository.Save(CreateAccount("11111111", "Max Mustermann"));
        repository.Save(CreateAccount("22222222", "Ada Lovelace"));

        Assert.Equal(2, repository.FindAll().Count);
    }

    [Fact]
    public void ClosedAccountRemainsStoredAndItsIdRemainsReserved()
    {
        var repository = new InMemoryAccountRepository();
        var account = CreateAccount("12345678", "Max Mustermann");
        repository.Save(account);

        account.Close();

        Assert.Same(account, repository.FindById(account.AccountId));
        Assert.True(repository.ExistsById(account.AccountId));
        Assert.Equal(AccountStatus.CLOSED, repository.FindAll().Single().Status);
    }

    [Fact]
    public void Save_RejectsNullAccount()
    {
        var repository = new InMemoryAccountRepository();

        Assert.Throws<ArgumentNullException>(() => repository.Save(null!));
    }

    private static Account CreateAccount(string accountId, string customerName) =>
        new(new AccountId(accountId), customerName, 0);
}
