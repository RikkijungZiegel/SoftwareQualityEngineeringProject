using BankingSystem.Domain;
using BankingSystem.Repository;
using BankingSystem.Service;
using Moq;

namespace BankingSystem.Tests;

public sealed class BankingServiceTests
{
    /// <summary>Never stored, so the repository answers <c>null</c> for it.</summary>
    private static readonly AccountId Unknown = new("99999999");

    private readonly Mock<IAccountRepository> _repository = new();
    private readonly Mock<IAccountIdGenerator> _generator = new();
    private readonly BankingService _service;

    public BankingServiceTests()
    {
        _generator.Setup(generator => generator.Next()).Returns(new AccountId("00000042"));
        _service = new BankingService(_repository.Object, _generator.Object);
    }

    [Fact]
    [Trait("TC", "TC-21")]
    public void OpenAccount_ForOneAccount_ConsultsTheGeneratorOnce()
    {
        _service.OpenAccount("Max Mustermann", 0);

        _generator.Verify(generator => generator.Next(), Times.Once);
    }

    [Fact]
    [Trait("TC", "TC-21")]
    public void OpenAccount_ForThreeAccounts_ConsultsTheGeneratorThreeTimes()
    {
        _service.OpenAccount("Max Mustermann", 0);
        _service.OpenAccount("Max Mustermann", 0);
        _service.OpenAccount("Erika Musterfrau", 0);

        _generator.Verify(generator => generator.Next(), Times.Exactly(3));
    }

    [Fact]
    [Trait("TC", "TC-21")]
    public void OpenAccount_ReturnsTheGeneratedIdentity()
    {
        Assert.Equal(new AccountId("00000042"), _service.OpenAccount("Max Mustermann", 0));
    }

    [Fact]
    [Trait("TC", "TC-21")]
    public void OperationsOnAnOpenedAccount_DoNotConsultTheGenerator()
    {
        var account = StoreAccount(100);

        _service.GetAccountDetails(account.Id);
        _service.Deposit(account.Id, 1);
        _service.Withdraw(account.Id, 101);
        _service.SetOverdraftLimit(account.Id, 1);
        _service.CloseAccount(account.Id);

        _generator.Verify(generator => generator.Next(), Times.Never);
    }

    [Fact]
    [Trait("TC", "TC-19")]
    public void OpenAccount_SavesTheNewAccount()
    {
        var saved = RecordSaves();

        _service.OpenAccount("Max Mustermann", 15_000);

        Assert.Equal(
            [new SavedState("00000042", "Max Mustermann", AccountStatus.ACTIVE, 15_000, 0)],
            saved);
    }

    [Fact]
    [Trait("TC", "TC-19")]
    public void Deposit_SavesTheIncreasedBalance()
    {
        var account = StoreAccount(10_000);
        var saved = RecordSaves();

        _service.Deposit(account.Id, 5_025);

        Assert.Equal(15_025, Assert.Single(saved).Balance);
    }

    [Fact]
    [Trait("TC", "TC-19")]
    public void Withdraw_SavesTheDecreasedBalance()
    {
        var account = StoreAccount(10_000);
        var saved = RecordSaves();

        _service.Withdraw(account.Id, 4_000);

        Assert.Equal(6_000, Assert.Single(saved).Balance);
    }

    [Fact]
    [Trait("TC", "TC-19")]
    public void SetOverdraftLimit_SavesTheNewLimit()
    {
        var account = StoreAccount(0);
        var saved = RecordSaves();

        _service.SetOverdraftLimit(account.Id, 50_000);

        Assert.Equal(50_000, Assert.Single(saved).OverdraftLimit);
    }

    [Fact]
    [Trait("TC", "TC-19")]
    public void CloseAccount_SavesTheClosedStatus()
    {
        var account = StoreAccount(0);
        var saved = RecordSaves();

        _service.CloseAccount(account.Id);

        Assert.Equal(AccountStatus.CLOSED, Assert.Single(saved).Status);
    }

    [Fact]
    [Trait("TC", "TC-19")]
    public void OpenAccount_WhenRejected_SavesNothing()
    {
        var saved = RecordSaves();

        Assert.Throws<InvalidAmountException>(() => _service.OpenAccount("Max Mustermann", -1));
        Assert.Empty(saved);
    }

    [Fact]
    [Trait("TC", "TC-19")]
    public void Withdraw_WhenRejected_SavesNothing()
    {
        var account = StoreAccount(10_000);
        var saved = RecordSaves();

        Assert.Throws<InsufficientFundsException>(() => _service.Withdraw(account.Id, 10_001));
        Assert.Empty(saved);
    }

    [Fact]
    [Trait("TC", "TC-20")]
    public void GetAccountDetails_ReturnsAllFiveFields()
    {
        var stored = new Account(new AccountId("00000001"), "Max Mustermann", 25_000);
        stored.SetOverdraftLimit(10_000);
        _repository.Setup(repository => repository.FindById(stored.Id)).Returns(stored);

        var details = _service.GetAccountDetails(new AccountId("00000001"));

        Assert.Equal("00000001", details.Id.Value);
        Assert.Equal("Max Mustermann", details.CustomerName);
        Assert.Equal(AccountStatus.ACTIVE, details.Status);
        Assert.Equal(25_000, details.BalanceInCents);
        Assert.Equal(10_000, details.OverdraftLimitInCents);
    }

    [Fact]
    [Trait("TC", "TC-20")]
    public void GetAccountDetails_OfAClosedAccount_ShowsItClosed()
    {
        var stored = StoreAccount(0);
        stored.Close();

        Assert.Equal(AccountStatus.CLOSED, _service.GetAccountDetails(stored.Id).Status);
    }

    [Fact]
    [Trait("TC", "TC-20")]
    public void GetAccountDetails_ForAnUnknownIdentity_IsRejected()
    {
        Assert.Throws<AccountNotFoundException>(() => _service.GetAccountDetails(Unknown));
    }

    [Fact]
    [Trait("TC", "TC-20")]
    public void Deposit_ForAnUnknownIdentity_IsRejected()
    {
        Assert.Throws<AccountNotFoundException>(() => _service.Deposit(Unknown, 1));
    }

    [Fact]
    [Trait("TC", "TC-20")]
    public void Withdraw_ForAnUnknownIdentity_IsRejected()
    {
        Assert.Throws<AccountNotFoundException>(() => _service.Withdraw(Unknown, 1));
    }

    [Fact]
    [Trait("TC", "TC-20")]
    public void SetOverdraftLimit_ForAnUnknownIdentity_IsRejected()
    {
        Assert.Throws<AccountNotFoundException>(() => _service.SetOverdraftLimit(Unknown, 1));
    }

    [Fact]
    [Trait("TC", "TC-20")]
    public void CloseAccount_ForAnUnknownIdentity_IsRejected()
    {
        Assert.Throws<AccountNotFoundException>(() => _service.CloseAccount(Unknown));
    }

    [Fact]
    public void GenerateCustomerReport_ReturnsMatchingAccountsAndTotal()
    {
        var service = new BankingService(new InMemoryAccountRepository(), new SequentialAccountIdGenerator());
        service.OpenAccount("Max Mustermann", 10_000);
        var second = service.OpenAccount("Max Mustermann", 0);
        service.SetOverdraftLimit(second, 2_500);
        service.Withdraw(second, 2_500);

        var report = service.GenerateCustomerReport("mAx MuStErMaNn");

        Assert.Equal("mAx MuStErMaNn", report.CustomerName);
        Assert.Equal(2, report.Summary.Accounts.Count);
        Assert.Equal(7_500, report.Summary.TotalInCents);
    }

    [Fact]
    public void GenerateBankReport_ReturnsEveryAccountAndTotal()
    {
        var service = new BankingService(new InMemoryAccountRepository(), new SequentialAccountIdGenerator());
        service.OpenAccount("Max Mustermann", 10_000);
        service.OpenAccount("Ada Lovelace", 20_000);
        var third = service.OpenAccount("Grace Hopper", 0);
        service.SetOverdraftLimit(third, 5_000);
        service.Withdraw(third, 5_000);

        var report = service.GenerateBankReport();

        Assert.Equal(3, report.Summary.Accounts.Count);
        Assert.Equal(25_000, report.Summary.TotalInCents);
    }

    private Account StoreAccount(long balance)
    {
        var account = new Account(new AccountId("00000001"), "Max Mustermann", balance);
        _repository.Setup(repository => repository.FindById(account.Id)).Returns(account);
        return account;
    }

    /// <summary>
    /// Copies the account at each call to Save. A reference would show later changes too, and so hide a
    /// Save made before the change.
    /// </summary>
    private List<SavedState> RecordSaves()
    {
        var saved = new List<SavedState>();
        _repository
            .Setup(repository => repository.Save(It.IsAny<Account>()))
            .Callback<Account>(account => saved.Add(new SavedState(
                account.Id.Value,
                account.CustomerName,
                account.Status,
                account.BalanceInCents,
                account.OverdraftLimitInCents)));
        return saved;
    }

    private sealed record SavedState(
        string Id, string CustomerName, AccountStatus Status, long Balance, long OverdraftLimit);
}
