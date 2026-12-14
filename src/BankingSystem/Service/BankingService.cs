using BankingSystem.Domain;
using BankingSystem.Repository;

namespace BankingSystem.Service;

/// <summary>Opens, closes and books on accounts, and looks one up.</summary>
/// <remarks>
/// Implements REQ-001, REQ-002, REQ-003, REQ-015, REQ-021, REQ-037, and REQ-008, REQ-009 until reporting
/// moves to its own service.
/// </remarks>
public sealed class BankingService
{
    private readonly IAccountRepository _accounts;
    private readonly IAccountIdGenerator _idGenerator;

    public BankingService(IAccountRepository accounts, IAccountIdGenerator idGenerator)
    {
        _accounts = accounts;
        _idGenerator = idGenerator;
    }

    public AccountId OpenAccount(string customerName, long initialBalanceInCents)
    {
        var account = new Account(_idGenerator.Next(), customerName, initialBalanceInCents);
        _accounts.Save(account);
        return account.Id;
    }

    public Account GetAccountDetails(AccountId id) => GetAccount(id);

    public void CloseAccount(AccountId id) => GetAccount(id).Close();

    public void Deposit(AccountId id, long amountInCents) => GetAccount(id).Deposit(amountInCents);

    public void Withdraw(AccountId id, long amountInCents) => GetAccount(id).Withdraw(amountInCents);

    public void SetOverdraftLimit(AccountId id, long newLimitInCents) =>
        GetAccount(id).SetOverdraftLimit(newLimitInCents);

    public CustomerReport GenerateCustomerReport(string customerName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerName);
        var accounts = _accounts.FindAll().Where(account => account.IsHeldBy(customerName));
        return new CustomerReport(customerName, BalanceSummary.Of(accounts));
    }

    public BankReport GenerateBankReport()
    {
        return new BankReport(BalanceSummary.Of(_accounts.FindAll()));
    }

    private Account GetAccount(AccountId id) =>
        _accounts.FindById(id) ?? throw new AccountNotFoundException(id);
}
