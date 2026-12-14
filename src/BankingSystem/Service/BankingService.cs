using BankingSystem.Domain;
using BankingSystem.Repository;

namespace BankingSystem.Service;

public sealed class BankingService
{
    private readonly IAccountRepository _accountRepository;

    public BankingService(IAccountRepository accountRepository)
    {
        ArgumentNullException.ThrowIfNull(accountRepository);
        _accountRepository = accountRepository;
    }

    public Account OpenAccount(string accountId, string customerName, long initialBalanceInCents)
    {
        var id = new AccountId(accountId);
        if (_accountRepository.FindById(id) is not null)
        {
            throw new DuplicateAccountIdException(id);
        }

        var account = new Account(id, customerName, initialBalanceInCents);
        _accountRepository.Save(account);
        return account;
    }

    public Account GetAccountDetails(string accountId) =>
        GetAccount(accountId);

    public void CloseAccount(string accountId) =>
        GetAccount(accountId).Close();

    public void Deposit(string accountId, long amountInCents) =>
        GetAccount(accountId).Deposit(amountInCents);

    public void Withdraw(string accountId, long amountInCents) =>
        GetAccount(accountId).Withdraw(amountInCents);

    public void SetOverdraftLimit(string accountId, long newLimitInCents) =>
        GetAccount(accountId).SetOverdraftLimit(newLimitInCents);

    public CustomerReport GenerateCustomerReport(string customerName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerName);
        var accounts = _accountRepository.FindAll().Where(account => account.IsHeldBy(customerName)).ToArray();
        return new CustomerReport(customerName, accounts);
    }

    public BankReport GenerateBankReport()
    {
        var accounts = _accountRepository.FindAll();
        return new BankReport(accounts);
    }

    private Account GetAccount(string accountId)
    {
        var id = new AccountId(accountId);
        return _accountRepository.FindById(id)
            ?? throw new AccountNotFoundException(id);
    }
}
