using BankingSystem.Domain;
using BankingSystem.Repository;
using BankingSystem.Service;
using Moq;

namespace BankingSystem.Tests;

public sealed class ReportServiceTests
{
    private readonly Mock<IAccountReader> _accounts = new();
    private readonly ReportService _service;

    public ReportServiceTests()
    {
        var closed = CreateAccount("00000004", "Max Mustermann", 0);
        closed.Close();
        Account[] stored =
        [
            CreateAccount("00000001", "Max Mustermann", 10_000),
            CreateAccount("00000002", "Erika Musterfrau", 20_000),
            CreateAccount("00000003", "max mustermann", 500),
            closed
        ];
        _accounts.Setup(accounts => accounts.FindAll()).Returns(stored);
        _service = new ReportService(_accounts.Object);
    }

    [Theory]
    [Trait("TC", "TC-31")]
    [InlineData("Max Mustermann")]
    [InlineData(" MAX MUSTERMANN ")]
    public void GenerateCustomerReport_ListsOnlyTheAccountsOfThatCustomer(string customerName)
    {
        var report = _service.GenerateCustomerReport(customerName);

        Assert.Equal(["00000001", "00000003", "00000004"], Identities(report.Summary));
    }

    [Fact]
    [Trait("TC", "TC-31")]
    public void GenerateCustomerReport_TotalsOnlyTheAccountsOfThatCustomer()
    {
        Assert.Equal(10_500, _service.GenerateCustomerReport("Max Mustermann").Summary.TotalInCents);
    }

    [Fact]
    [Trait("TC", "TC-31")]
    public void GenerateCustomerReport_NamesTheRequestedCustomer()
    {
        Assert.Equal("Erika Musterfrau", _service.GenerateCustomerReport("Erika Musterfrau").CustomerName);
    }

    [Theory]
    [Trait("TC", "TC-31")]
    [InlineData("Ada Lovelace")]
    [InlineData("")]
    [InlineData(" ")]
    public void GenerateCustomerReport_ForANameWithNoAccounts_IsEmptyWithATotalOfZero(string customerName)
    {
        var report = _service.GenerateCustomerReport(customerName);

        Assert.Empty(report.Summary.Accounts);
        Assert.Equal(0, report.Summary.TotalInCents);
    }

    [Fact]
    [Trait("TC", "TC-31")]
    public void GenerateBankReport_ListsEveryAccountOfEveryCustomer()
    {
        var report = _service.GenerateBankReport();

        Assert.Equal(["00000001", "00000002", "00000003", "00000004"], Identities(report.Summary));
    }

    [Fact]
    [Trait("TC", "TC-31")]
    public void GenerateBankReport_TotalsEveryAccount()
    {
        Assert.Equal(30_500, _service.GenerateBankReport().Summary.TotalInCents);
    }

    private static Account CreateAccount(string id, string customerName, long balance) =>
        new(new AccountId(id), customerName, balance);

    private static IEnumerable<string> Identities(BalanceSummary summary) =>
        summary.Accounts.Select(account => account.Id.Value);
}
