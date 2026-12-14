using BankingSystem.Cli;
using BankingSystem.Domain;
using BankingSystem.Repository;
using BankingSystem.Service;

namespace BankingSystem.Tests;

/// <summary>
/// The whole system, driven as a clerk drives it. The wording of the output is not specified (NR-08), so
/// these tests look only for the values a requirement asks to be shown, and at what was stored.
/// </summary>
public sealed class BankingCliTests
{
    private const string Open = "1";
    private const string Details = "2";
    private const string Close = "3";
    private const string Deposit = "4";
    private const string Withdraw = "5";
    private const string SetLimit = "6";
    private const string CustomerReport = "7";
    private const string BankReport = "8";
    private const string Quit = "0";

    private readonly InMemoryAccountRepository _repository = new();
    private SequentialAccountIdGenerator _idGenerator = new();

    [Fact]
    [Trait("TC", "TC-25")]
    public void Open_ReportsTheAssignedIdentity()
    {
        var output = Run(Open, "Max Mustermann", "0,00", Quit);

        Assert.Contains("00000001", output);
    }

    [Fact]
    [Trait("TC", "TC-25")]
    public void Open_StoresTheAccountWithTheBalanceInCents()
    {
        Run(Open, "Max Mustermann", "150,00", Quit);

        var account = Stored("00000001");
        Assert.Equal("Max Mustermann", account.CustomerName);
        Assert.Equal(15_000, account.BalanceInCents);
    }

    [Fact]
    [Trait("TC", "TC-25")]
    public void Details_ShowAllFiveFieldsWithAmountsInEuros()
    {
        Run(Open, "Max Mustermann", "250,00", SetLimit, "00000001", "100,00", Quit);

        var output = Run(Details, "00000001", Quit);

        Assert.Contains("00000001", output);
        Assert.Contains("Max Mustermann", output);
        Assert.Contains("ACTIVE", output);
        Assert.Contains("250,00", output);
        Assert.Contains("100,00", output);
    }

    [Theory]
    [Trait("TC", "TC-25")]
    [InlineData("99999999")]
    [InlineData("1")]
    [InlineData("")]
    public void Details_ForAnUnknownOrMalformedIdentity_AreRefusedAndTheSessionGoesOn(string id)
    {
        var output = Run(Details, id, Open, "Max Mustermann", "0,00", Quit);

        AssertReadable(output);
        Assert.Single(_repository.FindAll());
    }

    [Fact]
    [Trait("TC", "TC-25")]
    public void UnknownChoice_IsIgnoredAndTheSessionGoesOn()
    {
        Run("x", "", Open, "Max Mustermann", "0,00", Quit);

        Assert.Single(_repository.FindAll());
    }

    [Fact]
    [Trait("TC", "TC-25")]
    public void Quit_EndsTheSession()
    {
        Run(Quit, Open, "Max Mustermann", "0,00");

        Assert.Empty(_repository.FindAll());
    }

    /// <summary>A terminal can deliver more input after an end-of-input, so null must end the session itself.</summary>
    [Theory]
    [Trait("TC", "TC-25")]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void EndOfInput_AtAnyPromptOfAnOpening_EndsTheSession(int answersGiven)
    {
        string?[] opening = [Open, "Max Mustermann", "0,00"];

        Run([.. opening.Take(answersGiven), null, .. opening, Quit]);

        Assert.Empty(_repository.FindAll());
    }

    [Theory]
    [Trait("TC", "TC-25")]
    [InlineData(Details)]
    [InlineData(Close)]
    [InlineData(Deposit)]
    [InlineData(Deposit, "00000001")]
    [InlineData(CustomerReport)]
    public void EndOfInput_InAnyOtherDialogue_EndsTheSessionWithoutAnAttempt(params string[] answersGiven)
    {
        var output = Run([.. answersGiven, null, Open, "Max Mustermann", "0,00", Quit]);

        Assert.Empty(_repository.FindAll());
        Assert.DoesNotContain(new InvalidAccountIdException(null).Message, output);
    }

    [Fact]
    [Trait("TC", "TC-26")]
    public void DepositAndWithdraw_ChangeTheStoredBalance()
    {
        Run(Open, "Max Mustermann", "100,00",
            Deposit, "00000001", "50,25",
            Withdraw, "00000001", "40,00", Quit);

        Assert.Equal(11_025, Stored("00000001").BalanceInCents);
    }

    [Fact]
    [Trait("TC", "TC-26")]
    public void CustomerReport_AfterBookings_ShowsThatCustomersAccountsAndTotal()
    {
        OpenThreeAccountsAndBook();

        var output = Run(CustomerReport, "max mustermann", Quit);

        AssertInOrder(output, "00000001", "110,25", "00000003", "20,50", "130,75");
        Assert.DoesNotContain("00000002", output);
    }

    [Fact]
    [Trait("TC", "TC-26")]
    public void BankReport_AfterBookings_ShowsEveryAccountAndTheTotal()
    {
        OpenThreeAccountsAndBook();

        var output = Run(BankReport, Quit);

        AssertInOrder(output, "00000001", "110,25", "00000002", "300,00", "00000003", "20,50", "430,75");
    }

    private void OpenThreeAccountsAndBook() =>
        Run(Open, "Max Mustermann", "100,00",
            Open, "Erika Musterfrau", "300,00",
            Open, "Max Mustermann", "20,50",
            Deposit, "00000001", "50,25",
            Withdraw, "00000001", "40,00", Quit);

    private static void AssertInOrder(string output, params string[] values)
    {
        var position = 0;
        foreach (var value in values)
        {
            var found = output.IndexOf(value, position, StringComparison.Ordinal);
            Assert.True(found >= 0, $"'{value}' is missing after position {position} of: {output}");
            position = found + value.Length;
        }
    }

    [Fact]
    [Trait("TC", "TC-27")]
    public void Close_MarksTheAccountClosedInItsDetails()
    {
        var output = Run(Open, "Max Mustermann", "0,00", Close, "00000001", Details, "00000001", Quit);

        Assert.Contains("CLOSED", output);
        Assert.Equal(AccountStatus.CLOSED, Stored("00000001").Status);
    }

    [Theory]
    [Trait("TC", "TC-27")]
    [InlineData(Deposit, "10,00")]
    [InlineData(Withdraw, "10,00")]
    [InlineData(SetLimit, "10,00")]
    [InlineData(Close)]
    public void AnyOperationOnAClosedAccount_IsRefusedReadablyAndTheSessionGoesOn(string choice, string? amount = null)
    {
        Run(Open, "Max Mustermann", "0,00", Close, "00000001", Quit);
        string[] request = amount is null ? [choice, "00000001"] : [choice, "00000001", amount];

        var output = Run([.. request, Open, "Erika Musterfrau", "0,00", Quit]);

        Assert.Contains(new AccountClosedException(new AccountId("00000001")).Message, output);
        AssertReadable(output);
        Assert.Equal(2, _repository.FindAll().Count);
    }

    [Fact]
    [Trait("TC", "TC-28")]
    public void SetLimit_ThenWithdrawBeyondTheBalance_ShowsTheNegativeBalance()
    {
        var output = Run(
            Open, "Max Mustermann", "0,00",
            SetLimit, "00000001", "500,00",
            Withdraw, "00000001", "300,00",
            Details, "00000001", Quit);

        Assert.Contains("-300,00", output);
        Assert.Equal(-30_000, Stored("00000001").BalanceInCents);
    }

    [Theory]
    [Trait("TC", "TC-28")]
    [InlineData("200,00")]
    [InlineData("-1,00")]
    public void SetLimit_BelowTheCurrentOverdraftOrNegative_IsRefusedAndTheLimitKept(string newLimit)
    {
        var output = Run(
            Open, "Max Mustermann", "0,00",
            SetLimit, "00000001", "500,00",
            Withdraw, "00000001", "300,00",
            SetLimit, "00000001", newLimit, Quit);

        AssertReadable(output);
        Assert.Equal(50_000, Stored("00000001").OverdraftLimitInCents);
    }

    [Theory]
    [Trait("TC", "TC-29")]
    [InlineData("25,50")]
    [InlineData("25.50")]
    public void Amount_WithEitherSeparator_IsAcceptedAndShownWithAComma(string amount)
    {
        var output = Run(Open, "Max Mustermann", amount, Details, "00000001", Quit);

        Assert.Equal(2_550, Stored("00000001").BalanceInCents);
        Assert.Contains("25,50", output);
        Assert.DoesNotContain("25.50", output);
    }

    [Fact]
    [Trait("TC", "TC-29")]
    public void MalformedAmount_IsAskedForAgainUntilItIsValid()
    {
        Run(Open, "Max Mustermann", "25", "25,5", "25,555", "abc", "", "99999999999999999999,00", "40,00", Quit);

        Assert.Equal(4_000, Stored("00000001").BalanceInCents);
    }

    [Theory]
    [Trait("TC", "TC-29")]
    [InlineData(Deposit, 14_000, 0)]
    [InlineData(Withdraw, 6_000, 0)]
    [InlineData(SetLimit, 10_000, 4_000)]
    public void MalformedAmount_InAnOperationOnAnAccount_IsAskedForAgain(string choice, long balance, long limit)
    {
        Run(Open, "Max Mustermann", "100,00", Quit);

        Run(choice, "00000001", "abc", "40,00", Quit);

        Assert.Equal(balance, Stored("00000001").BalanceInCents);
        Assert.Equal(limit, Stored("00000001").OverdraftLimitInCents);
    }

    [Fact]
    [Trait("TC", "TC-29")]
    public void WellFormedNegativeAmount_IsRefusedByTheDomainAndNotAskedForAgain()
    {
        var output = Run(
            Open, "Max Mustermann", "100,00",
            Deposit, "00000001", "-5,00",
            Deposit, "00000001", "1,00", Quit);

        AssertReadable(output);
        Assert.Equal(10_100, Stored("00000001").BalanceInCents);
    }

    [Fact]
    [Trait("TC", "TC-29")]
    public void EndOfInput_WhileAnAmountIsAskedForAgain_EndsTheSession()
    {
        Run(Open, "Max Mustermann", "abc", null, "40,00", Quit);

        Assert.Empty(_repository.FindAll());
    }

    [Fact]
    [Trait("TC", "TC-30")]
    public void CustomerReport_ForAnUnknownCustomer_IsEmptyWithATotalOfZero()
    {
        Run(Open, "Max Mustermann", "150,25", Quit);

        var output = Run(CustomerReport, "Erika Musterfrau", Quit);

        Assert.Contains("0,00", output);
        Assert.DoesNotContain("00000001", output);
        AssertReadable(output);
    }

    [Fact]
    [Trait("TC", "TC-30")]
    public void Open_WithNoIdentityLeft_IsRefusedReadablyAndCreatesNoAccount()
    {
        _idGenerator = new SequentialAccountIdGenerator(new AccountId("99999999"));

        var output = Run(
            Open, "Max Mustermann", "0,00",
            Open, "Erika Musterfrau", "0,00",
            Deposit, "99999999", "10,00", Quit);

        Assert.Contains(new AccountIdSpaceExhaustedException().Message, output);
        AssertReadable(output);
        Assert.Equal(1_000, Assert.Single(_repository.FindAll()).BalanceInCents);
    }

    /// <summary>Runs one session over the accounts of the earlier ones and returns what it showed.</summary>
    private string Run(params string?[] lines)
    {
        var output = new StringWriter();
        new BankingCli(
            new BankingService(_repository, _idGenerator),
            new ReportService(_repository),
            new ScriptedInput(lines),
            output).Run();
        return output.ToString();
    }

    private Account Stored(string id) => _repository.FindById(new AccountId(id))!;

    private static void AssertReadable(string output)
    {
        Assert.DoesNotContain("Exception", output);
        Assert.DoesNotContain("   at ", output);
    }

    /// <summary>Answers each prompt with the next line; null is an end-of-input.</summary>
    private sealed class ScriptedInput(IEnumerable<string?> lines) : TextReader
    {
        private readonly Queue<string?> _lines = new(lines);

        public override string? ReadLine() => _lines.TryDequeue(out var line) ? line : null;
    }
}
