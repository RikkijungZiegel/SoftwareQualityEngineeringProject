using System.Diagnostics.CodeAnalysis;
using BankingSystem.Cli;
using BankingSystem.Repository;
using BankingSystem.Service;

namespace BankingSystem;

/// <summary>Composition root: the only place that names the concrete adapters.</summary>
/// <remarks>Implements REQ-011, REQ-012, REQ-021.</remarks>
[ExcludeFromCodeCoverage]
internal static class Program
{
    private static void Main()
    {
        var repository = new InMemoryAccountRepository();
        var bankingService = new BankingService(repository, new SequentialAccountIdGenerator());
        var reportService = new ReportService(repository);
        new BankingCli(bankingService, reportService, Console.In, Console.Out).Run();
    }
}
