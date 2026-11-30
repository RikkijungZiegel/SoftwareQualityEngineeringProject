using BankingSystem.Domain;

namespace BankingSystem.Repository;

public interface IAccountRepository
{
    void Save(Account account);
    Account? FindById(AccountId accountId);
    bool ExistsById(AccountId accountId);
    IReadOnlyList<Account> FindByCustomerName(string customerName);
    IReadOnlyList<Account> FindAll();
}
