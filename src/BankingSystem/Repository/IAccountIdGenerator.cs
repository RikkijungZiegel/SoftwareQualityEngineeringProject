using System.Diagnostics.CodeAnalysis;
using BankingSystem.Domain;

namespace BankingSystem.Repository;

/// <summary>Issues the identity of each newly opened account.</summary>
/// <remarks>Implements REQ-021.</remarks>
public interface IAccountIdGenerator
{
    /// <summary>The next identity. Identities strictly increase, so none is issued twice.</summary>
    [SuppressMessage("Naming", "CA1716:Identifiers should not match keywords",
        Justification = "The architecture names this member, and no Visual Basic code implements it.")]
    AccountId Next();
}
