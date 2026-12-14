using BankingSystem.Domain;

namespace BankingSystem.Repository;

/// <summary>Write access to the stored accounts. There is no deletion, so closed accounts are retained.</summary>
/// <remarks>Implements REQ-004, REQ-010, REQ-023.</remarks>
public interface IAccountWriter
{
    /// <summary>Records an account's current state, new or changed. Called after every state change.</summary>
    void Save(Account account);
}
