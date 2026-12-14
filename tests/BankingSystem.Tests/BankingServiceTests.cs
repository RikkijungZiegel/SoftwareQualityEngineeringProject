using BankingSystem.Domain;
using BankingSystem.Repository;
using BankingSystem.Service;
using Moq;

namespace BankingSystem.Tests;

public sealed class BankingServiceTests
{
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
        var account = new Account(new AccountId("00000001"), "Max Mustermann", 100);
        _repository.Setup(repository => repository.FindById(account.Id)).Returns(account);

        _service.GetAccountDetails(account.Id);
        _service.Deposit(account.Id, 1);
        _service.Withdraw(account.Id, 101);
        _service.SetOverdraftLimit(account.Id, 1);
        _service.CloseAccount(account.Id);

        _generator.Verify(generator => generator.Next(), Times.Never);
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
}
