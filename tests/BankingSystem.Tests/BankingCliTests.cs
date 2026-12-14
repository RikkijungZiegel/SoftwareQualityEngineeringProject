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
            "Max Mustermann",
            "2500",
            "2",
            "00000001",
            "0");

        Assert.Contains("Account 00000001 opened.", output);
        Assert.Contains("Account ID: 00000001; Customer: Max Mustermann; Status: ACTIVE; Balance: 2500 cents", output);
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

    [Fact]
    public void Run_DepositsAndWithdrawsThenShowsUpdatedReports()
    {
        var output = RunCli(
            "1",
            "Max Mustermann",
            "1000",
            "4",
            "00000001",
            "500",
            "5",
            "00000001",
            "200",
            "7",
            "Max Mustermann",
            "8",
            "0");

        Assert.Contains("Customer: Max Mustermann", output);
        Assert.Contains("Total balance: 1300 cents", output);
        Assert.Contains("Total bank balance: 1300 cents", output);
        Assert.Contains("00000001: Max Mustermann, 1300 cents, ACTIVE", output);
    }

    private static string RunCli(params string[] inputs)
    {
        var repository = new InMemoryAccountRepository();
        var bankingService = new BankingService(repository, new SequentialAccountIdGenerator());
        var reportService = new ReportService(repository);
        using var input = new StringReader(string.Join(Environment.NewLine, inputs));
        using var output = new StringWriter();
        new BankingCli(bankingService, reportService, input, output).Run();
        return output.ToString();
    }
}
