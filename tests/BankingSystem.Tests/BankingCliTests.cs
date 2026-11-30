using BankingSystem.Cli;
using BankingSystem.Repository;
using BankingSystem.Service;

namespace BankingSystem.Tests;

public sealed class BankingCliTests
{
    [Fact]
    public void Run_OpensAccountDisplaysDetailsAndExits()
    {
        var output = RunCli(
            "1",
            "12345678",
            "Max Mustermann",
            "2500",
            "2",
            "12345678",
            "0");

        Assert.Contains("Account 12345678 opened.", output);
        Assert.Contains("Account ID: 12345678; Customer: Max Mustermann; Status: ACTIVE; Balance: 2500 cents", output);
        Assert.Contains("Goodbye.", output);
    }

    [Fact]
    public void Run_ShowsErrorsAndContinuesToExit()
    {
        var output = RunCli(
            "2",
            "99999999",
            "invalid",
            "0");

        Assert.Contains("Error: Account '99999999' was not found.", output);
        Assert.Contains("Invalid selection.", output);
        Assert.Contains("Goodbye.", output);
    }

    private static string RunCli(params string[] inputs)
    {
        var bankingService = new BankingService(new InMemoryAccountRepository());
        using var input = new StringReader(string.Join(Environment.NewLine, inputs));
        using var output = new StringWriter();
        new BankingCli(bankingService, input, output).Run();
        return output.ToString();
    }
}
