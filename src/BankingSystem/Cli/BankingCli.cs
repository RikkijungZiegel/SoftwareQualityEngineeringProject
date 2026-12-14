using System.Globalization;
using BankingSystem.Domain;
using BankingSystem.Service;

namespace BankingSystem.Cli;

public sealed class BankingCli
{
    private readonly BankingService _bankingService;
    private readonly ReportService _reportService;
    private readonly TextReader _input;
    private readonly TextWriter _output;
    private bool _inputEnded;

    public BankingCli(
        BankingService bankingService, ReportService reportService, TextReader input, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(bankingService);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);

        _bankingService = bankingService;
        _reportService = reportService;
        _input = input;
        _output = output;
    }

    public void Run()
    {
        _output.WriteLine("Banking System");
        while (!_inputEnded)
        {
            WriteMenu();
            var selection = ReadLine();
            if (selection is null)
            {
                return;
            }

            switch (selection)
            {
                case "1":
                    Execute(OpenAccount);
                    break;
                case "2":
                    Execute(ShowAccountDetails);
                    break;
                case "3":
                    Execute(CloseAccount);
                    break;
                case "4":
                    Execute(Deposit);
                    break;
                case "5":
                    Execute(Withdraw);
                    break;
                case "6":
                    Execute(SetOverdraftLimit);
                    break;
                case "7":
                    Execute(ShowCustomerReport);
                    break;
                case "8":
                    Execute(ShowBankReport);
                    break;
                case "0":
                    _output.WriteLine("Goodbye.");
                    return;
                default:
                    _output.WriteLine("Invalid selection.");
                    break;
            }
        }
    }

    private void WriteMenu()
    {
        _output.WriteLine();
        _output.WriteLine("1. Open account");
        _output.WriteLine("2. Account details");
        _output.WriteLine("3. Close account");
        _output.WriteLine("4. Deposit");
        _output.WriteLine("5. Withdraw");
        _output.WriteLine("6. Set overdraft limit");
        _output.WriteLine("7. Customer report");
        _output.WriteLine("8. Bank report");
        _output.WriteLine("0. Exit");
        _output.Write("Selection: ");
    }

    private void OpenAccount()
    {
        _output.Write("Customer name: ");
        var customerName = ReadLine();
        _output.Write("Initial balance in cents: ");
        if (customerName is null || !TryReadAmount(out var balance))
        {
            return;
        }

        var id = _bankingService.OpenAccount(customerName, balance);
        _output.WriteLine($"Account {id} opened.");
    }

    private void ShowAccountDetails()
    {
        _output.Write("Account ID: ");
        var accountId = ReadLine();
        if (accountId is null)
        {
            return;
        }

        var account = _bankingService.GetAccountDetails(new AccountId(accountId));
        _output.WriteLine(
            $"Account ID: {account.Id}; Customer: {account.CustomerName}; " +
            $"Status: {account.Status}; Balance: {account.BalanceInCents} cents; " +
            $"Overdraft limit: {account.OverdraftLimitInCents} cents");
    }

    private void CloseAccount()
    {
        _output.Write("Account ID: ");
        var accountId = ReadLine();
        if (accountId is null)
        {
            return;
        }

        _bankingService.CloseAccount(new AccountId(accountId));
        _output.WriteLine($"Account {accountId} closed.");
    }

    private void Deposit() => RunTransaction("Deposit amount in cents: ", _bankingService.Deposit);

    private void Withdraw() => RunTransaction("Withdrawal amount in cents: ", _bankingService.Withdraw);

    private void SetOverdraftLimit() =>
        RunTransaction("New overdraft limit in cents: ", _bankingService.SetOverdraftLimit);

    private void RunTransaction(string amountPrompt, Action<AccountId, long> operation)
    {
        _output.Write("Account ID: ");
        var accountId = ReadLine();
        _output.Write(amountPrompt);
        if (accountId is null || !TryReadAmount(out var amount))
        {
            return;
        }

        operation(new AccountId(accountId), amount);
        _output.WriteLine("Operation completed.");
    }

    private void ShowCustomerReport()
    {
        _output.Write("Customer name: ");
        var customerName = ReadLine();
        if (customerName is null)
        {
            return;
        }

        var report = _reportService.GenerateCustomerReport(customerName);
        _output.WriteLine($"Customer: {report.CustomerName}");
        WriteAccounts(report.Summary.Accounts);
        _output.WriteLine($"Total balance: {report.Summary.TotalInCents} cents");
    }

    private void ShowBankReport()
    {
        var report = _reportService.GenerateBankReport();
        WriteAccounts(report.Summary.Accounts);
        _output.WriteLine($"Total bank balance: {report.Summary.TotalInCents} cents");
    }

    private void WriteAccounts(IReadOnlyList<Account> accounts)
    {
        foreach (var account in accounts)
        {
            _output.WriteLine(
                $"{account.Id}: {account.CustomerName}, " +
                $"{account.BalanceInCents} cents, {account.Status}");
        }
    }

    private void Execute(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception) when (
            exception is DomainException
                or ArgumentException
                or InvalidOperationException
                or OverflowException)
        {
            _output.WriteLine($"Error: {exception.Message}");
        }
    }

    private bool TryReadAmount(out long amount)
    {
        var input = ReadLine();
        if (input is not null && long.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out amount))
        {
            return true;
        }

        amount = 0;
        if (!_inputEnded)
        {
            _output.WriteLine("Invalid amount. Enter a whole number of cents.");
        }

        return false;
    }

    private string? ReadLine()
    {
        var line = _input.ReadLine();
        if (line is null)
        {
            _inputEnded = true;
        }

        return line;
    }
}
