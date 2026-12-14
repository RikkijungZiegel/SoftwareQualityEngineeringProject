using BankingSystem.Domain;
using BankingSystem.Repository;

namespace BankingSystem.Tests;

public sealed class InMemoryAccountRepositoryTests
{
    [Fact]
    [Trait("TC", "TC-18")]
    public void FindById_ForASavedAccount_ReturnsIt()
    {
        var repository = new InMemoryAccountRepository();
        var account = CreateAccount("00000001");
        repository.Save(account);
        repository.Save(CreateAccount("00000002"));

        Assert.Same(account, repository.FindById(new AccountId("00000001")));
    }

    [Fact]
    [Trait("TC", "TC-18")]
    public void FindById_ForAnUnknownIdentity_ReturnsNull()
    {
        var repository = new InMemoryAccountRepository();
        repository.Save(CreateAccount("00000001"));

        Assert.Null(repository.FindById(new AccountId("99999999")));
    }

    [Fact]
    [Trait("TC", "TC-18")]
    public void FindById_ForAClosedAccount_ReturnsIt()
    {
        var repository = new InMemoryAccountRepository();
        var account = CreateClosedAccount("00000001");
        repository.Save(account);

        Assert.Same(account, repository.FindById(new AccountId("00000001")));
    }

    [Fact]
    [Trait("TC", "TC-18")]
    public void Save_ForAnIdentityAlreadyStored_ReplacesTheStoredAccount()
    {
        var repository = new InMemoryAccountRepository();
        repository.Save(CreateAccount("00000001"));
        var changed = CreateAccount("00000001", 500);

        repository.Save(changed);

        Assert.Same(changed, Assert.Single(repository.FindAll()));
    }

    [Fact]
    [Trait("TC", "TC-18")]
    public void FindAll_WithActiveAndClosedAccounts_ReturnsBoth()
    {
        var repository = new InMemoryAccountRepository();
        var active = CreateAccount("00000001");
        var closed = CreateClosedAccount("00000002");
        repository.Save(active);
        repository.Save(closed);

        Assert.Equivalent(new[] { active, closed }, repository.FindAll(), strict: true);
    }

    [Fact]
    [Trait("TC", "TC-18")]
    public void FindAll_OnANewRepository_HoldsNothingFromAnEarlierOne()
    {
        new InMemoryAccountRepository().Save(CreateAccount("00000001"));

        Assert.Empty(new InMemoryAccountRepository().FindAll());
    }

    private static Account CreateAccount(string id, long initialBalance = 0) =>
        new(new AccountId(id), "Max Mustermann", initialBalance);

    private static Account CreateClosedAccount(string id)
    {
        var account = CreateAccount(id);
        account.Close();
        return account;
    }
}
