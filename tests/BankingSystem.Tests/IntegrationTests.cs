using BankingSystem.Domain;
using BankingSystem.Repository;
using BankingSystem.Service;

namespace BankingSystem.Tests;

/// <summary>The services, the domain and the real in-memory repository working together.</summary>
public sealed class IntegrationTests
{
    private readonly InMemoryAccountRepository _repository = new();
    private readonly BankingService _banking;
    private readonly ReportService _reports;

    public IntegrationTests()
    {
        _banking = new BankingService(_repository, new SequentialAccountIdGenerator());
        _reports = new ReportService(_repository);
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

    [Theory]
    [Trait("TC", "TC-23")]
    [InlineData("Max Mustermann")]
    [InlineData("max mustermann")]
    [InlineData(" Max Mustermann ")]
    public void CustomerReport_ListsThatCustomersAccountsInOrderOfIdentity(string customerName)
    {
        OpenAccountsOfTwoCustomers();

        var report = _reports.GenerateCustomerReport(customerName);

        Assert.Equal(["00000001", "00000002", "00000003"], Identities(report.Summary));
    }

    [Fact]
    [Trait("TC", "TC-23")]
    public void CustomerReport_ShowsEachBalanceAndTheirTotal()
    {
        OpenAccountsOfTwoCustomers();

        var summary = _reports.GenerateCustomerReport("Max Mustermann").Summary;

        Assert.Equal([-2_500, 10_000, 0], summary.Accounts.Select(account => account.BalanceInCents));
        Assert.Equal(7_500, summary.TotalInCents);
    }

    [Fact]
    [Trait("TC", "TC-23")]
    public void CustomerReport_ShowsTheStatusOfEachAccount()
    {
        OpenAccountsOfTwoCustomers();

        var summary = _reports.GenerateCustomerReport("Max Mustermann").Summary;

        Assert.Equal(
            [AccountStatus.ACTIVE, AccountStatus.ACTIVE, AccountStatus.CLOSED],
            summary.Accounts.Select(account => account.Status));
    }

    [Fact]
    [Trait("TC", "TC-24")]
    public void BankReport_ListsEveryAccountInOrderOfIdentity()
    {
        OpenAccountsOfTwoCustomers();

        var report = _reports.GenerateBankReport();

        Assert.Equal(["00000001", "00000002", "00000003", "00000004"], Identities(report.Summary));
    }

    [Fact]
    [Trait("TC", "TC-24")]
    public void BankReport_TotalsTheHoldingsOfTheBank()
    {
        OpenAccountsOfTwoCustomers();

        Assert.Equal(27_500, _reports.GenerateBankReport().Summary.TotalInCents);
    }

    [Fact]
    [Trait("TC", "TC-24")]
    public void BankReport_ShowsTheStatusOfEachAccount()
    {
        OpenAccountsOfTwoCustomers();

        Assert.Equal(
            [AccountStatus.ACTIVE, AccountStatus.ACTIVE, AccountStatus.CLOSED, AccountStatus.ACTIVE],
            _reports.GenerateBankReport().Summary.Accounts.Select(account => account.Status));
    }

    /// <summary>
    /// The accounts of US-09, with a closed one and another customer's. Opened out of order, because the
    /// store returns them in the order they were saved, which would hide a missing sort.
    /// </summary>
    private void OpenAccountsOfTwoCustomers()
    {
        OpenAccount("00000004", "Erika Musterfrau", 20_000);
        _banking.CloseAccount(OpenAccount("00000003", " max mustermann", 0));
        OpenAccount("00000002", "Max Mustermann", 10_000);
        var overdrawn = OpenAccount("00000001", "Max Mustermann", 0);
        _banking.SetOverdraftLimit(overdrawn, 5_000);
        _banking.Withdraw(overdrawn, 2_500);
    }

    private AccountId OpenAccount(string id, string customerName, long initialBalance) =>
        new BankingService(_repository, new SequentialAccountIdGenerator(new AccountId(id)))
            .OpenAccount(customerName, initialBalance);

    private static IEnumerable<string> Identities(BalanceSummary summary) =>
        summary.Accounts.Select(account => account.Id.Value);
}
