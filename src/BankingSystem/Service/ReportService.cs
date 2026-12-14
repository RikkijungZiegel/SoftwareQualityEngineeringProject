using BankingSystem.Repository;

namespace BankingSystem.Service;

/// <summary>Reports on the accounts of one customer, or of the whole bank, with read access only.</summary>
/// <remarks>Implements REQ-008, REQ-009, REQ-024, REQ-031.</remarks>
public sealed class ReportService
{
    private readonly IAccountReader _accounts;

    public ReportService(IAccountReader accounts)
    {
        _accounts = accounts;
    }

    /// <summary>A name with no accounts yields an empty report, not an error.</summary>
    public CustomerReport GenerateCustomerReport(string customerName) =>
        new(customerName, BalanceSummary.Of(_accounts.FindAll().Where(account => account.IsHeldBy(customerName))));

    public BankReport GenerateBankReport() => new(BalanceSummary.Of(_accounts.FindAll()));
}
