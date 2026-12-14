using BankingSystem.Domain;

namespace BankingSystem.Tests;

public sealed class DomainTests
{
    /// <summary>The cap of REQ-032, restated here so the tests do not depend on the production constant.</summary>
    private const long MaximumInCents = 1_000_000_000_000;

    [Theory]
    [Trait("TC", "TC-01")]
    [InlineData("00000001")]
    [InlineData("01234567")]
    [InlineData("99999999")]
    public void AccountId_WithEightDigitsNotAllZero_IsAccepted(string value)
    {
        Assert.Equal(value, new AccountId(value).Value);
    }

    [Theory]
    [Trait("TC", "TC-01")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0000000")]
    [InlineData("1234567")]
    [InlineData("00000000")]
    [InlineData("000000000")]
    [InlineData("123456789")]
    [InlineData("1234abcd")]
    [InlineData("-1234567")]
    [InlineData(" 1234567")]
    [InlineData(" 12345678 ")]
    [InlineData("\uFF11\uFF12\uFF13\uFF14\uFF15\uFF16\uFF17\uFF18")]
    public void AccountId_WithInvalidFormat_IsRejected(string? value)
    {
        Assert.Throws<InvalidAccountIdException>(() => new AccountId(value));
    }

    [Fact]
    [Trait("TC", "TC-01")]
    public void Account_WithUninitialisedAccountId_IsRejected()
    {
        Assert.Throws<InvalidAccountIdException>(() =>
            new Account(default, "Max Mustermann", 0));
    }

    [Theory]
    [Trait("TC", "TC-02")]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(15_000)]
    [InlineData(MaximumInCents)]
    public void Account_WithInitialBalanceInRange_IsCreatedWithThatBalance(long initialBalance)
    {
        var account = CreateAccount(initialBalance);

        Assert.Equal(initialBalance, account.BalanceInCents);
    }

    [Fact]
    [Trait("TC", "TC-02")]
    public void Account_WhenCreated_KeepsTheGivenIdentity()
    {
        var id = new AccountId("12345678");

        Assert.Equal(id, new Account(id, "Max Mustermann", 0).Id);
    }

    [Fact]
    [Trait("TC", "TC-02")]
    public void Account_WhenCreated_IsActive()
    {
        Assert.Equal(AccountStatus.ACTIVE, CreateAccount().Status);
    }

    [Fact]
    [Trait("TC", "TC-02")]
    public void Account_WhenCreated_HasNoOverdraftLimit()
    {
        Assert.Equal(0, CreateAccount().OverdraftLimitInCents);
    }

    [Theory]
    [Trait("TC", "TC-02")]
    [InlineData(-1)]
    [InlineData(long.MinValue)]
    public void Account_WithNegativeInitialBalance_IsRejected(long initialBalance)
    {
        Assert.Throws<InvalidAmountException>(() => CreateAccount(initialBalance));
    }

    [Theory]
    [Trait("TC", "TC-02")]
    [InlineData(MaximumInCents + 1)]
    [InlineData(long.MaxValue)]
    public void Account_WithInitialBalanceAboveMaximum_IsRejected(long initialBalance)
    {
        Assert.Throws<InvalidAmountException>(() => CreateAccount(initialBalance));
    }

    [Theory]
    [Trait("TC", "TC-03")]
    [InlineData("a", "a")]
    [InlineData("Max Mustermann", "Max Mustermann")]
    [InlineData(" Max Mustermann ", "Max Mustermann")]
    public void Account_WithNonEmptyCustomerName_KeepsTheNameTrimmed(string customerName, string expected)
    {
        Assert.Equal(expected, CreateAccount(customerName: customerName).CustomerName);
    }

    [Theory]
    [Trait("TC", "TC-03")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void Account_WithCustomerNameEmptyAfterTrimming_IsRejected(string? customerName)
    {
        Assert.Throws<InvalidCustomerNameException>(() => CreateAccount(customerName: customerName!));
    }

    [Fact]
    [Trait("TC", "TC-03")]
    public void Account_WithEmptyNameAndNegativeBalance_IsRejectedForTheName()
    {
        Assert.Throws<InvalidCustomerNameException>(() => CreateAccount(-1, " "));
    }

    [Theory]
    [Trait("TC", "TC-03")]
    [InlineData("Max Mustermann")]
    [InlineData("max mustermann")]
    [InlineData("MAX MUSTERMANN")]
    [InlineData(" Max Mustermann ")]
    public void IsHeldBy_SameNameIgnoringCaseAndSurroundingWhitespace_IsTrue(string customerName)
    {
        Assert.True(CreateAccount(customerName: "Max Mustermann").IsHeldBy(customerName));
    }

    [Theory]
    [Trait("TC", "TC-03")]
    [InlineData("MaxMustermann")]
    [InlineData("Max  Mustermann")]
    [InlineData("Max")]
    [InlineData("Erika Musterfrau")]
    [InlineData("")]
    public void IsHeldBy_DifferentName_IsFalse(string customerName)
    {
        Assert.False(CreateAccount(customerName: "Max Mustermann").IsHeldBy(customerName));
    }

    [Fact]
    [Trait("TC", "TC-03")]
    public void IsHeldBy_SeveralAccountsUnderOneName_IsTrueForEach()
    {
        Account[] accounts =
        [
            new(new AccountId("00000001"), "Max Mustermann", 0),
            new(new AccountId("00000002"), " max mustermann", 0)
        ];

        Assert.All(accounts, account => Assert.True(account.IsHeldBy("Max Mustermann")));
    }

    [Theory]
    [Trait("TC", "TC-04")]
    [InlineData(0, 1, 1)]
    [InlineData(10_000, 5_025, 15_025)]
    [InlineData(0, MaximumInCents, MaximumInCents)]
    [InlineData(MaximumInCents - 1, 1, MaximumInCents)]
    public void Deposit_OfPositiveAmountUpToMaximum_IncreasesBalance(long balance, long amount, long expected)
    {
        var account = CreateAccount(balance);

        account.Deposit(amount);

        Assert.Equal(expected, account.BalanceInCents);
    }

    [Fact]
    [Trait("TC", "TC-04")]
    public void Deposit_OfZero_IsRejectedAndBalanceUnchanged()
    {
        var account = CreateAccount(10_000);

        Assert.Throws<InvalidAmountException>(() => account.Deposit(0));
        Assert.Equal(10_000, account.BalanceInCents);
    }

    [Theory]
    [Trait("TC", "TC-04")]
    [InlineData(-1)]
    [InlineData(-500)]
    [InlineData(long.MinValue)]
    public void Deposit_OfNegativeAmount_IsRejectedAndBalanceUnchanged(long amount)
    {
        var account = CreateAccount(10_000);

        Assert.Throws<InvalidAmountException>(() => account.Deposit(amount));
        Assert.Equal(10_000, account.BalanceInCents);
    }

    [Theory]
    [Trait("TC", "TC-04")]
    [InlineData(0, MaximumInCents + 1)]
    [InlineData(1, MaximumInCents)]
    [InlineData(MaximumInCents, 1)]
    [InlineData(10_000, long.MaxValue)]
    public void Deposit_BeyondMaximumBalance_IsRejectedAndBalanceUnchanged(long balance, long amount)
    {
        var account = CreateAccount(balance);

        Assert.Throws<InvalidAmountException>(() => account.Deposit(amount));
        Assert.Equal(balance, account.BalanceInCents);
    }

    [Theory]
    [Trait("TC", "TC-05")]
    [InlineData(10_000, 0, 4_000, 6_000)]
    [InlineData(10_000, 5_000, 12_000, -2_000)]
    public void Withdraw_WithinAvailableFunds_DecreasesBalance(long balance, long limit, long amount, long expected)
    {
        var account = CreateAccountWithLimit(balance, limit);

        account.Withdraw(amount);

        Assert.Equal(expected, account.BalanceInCents);
    }

    [Theory]
    [Trait("TC", "TC-05")]
    [InlineData(10_000, 0)]
    [InlineData(10_000, 5_000)]
    [InlineData(0, 5_000)]
    [InlineData(MaximumInCents, MaximumInCents)]
    public void Withdraw_AtExactlyAvailableFunds_Succeeds(long balance, long limit)
    {
        var account = CreateAccountWithLimit(balance, limit);

        account.Withdraw(balance + limit);

        Assert.Equal(-limit, account.BalanceInCents);
    }

    [Theory]
    [Trait("TC", "TC-05")]
    [InlineData(0, 0, 1)]
    [InlineData(10_000, 0, 10_001)]
    [InlineData(10_000, 5_000, 15_001)]
    [InlineData(10_000, 5_000, long.MaxValue)]
    public void Withdraw_BeyondAvailableFunds_IsRejectedAndBalanceUnchanged(long balance, long limit, long amount)
    {
        var account = CreateAccountWithLimit(balance, limit);

        Assert.Throws<InsufficientFundsException>(() => account.Withdraw(amount));
        Assert.Equal(balance, account.BalanceInCents);
    }

    [Fact]
    [Trait("TC", "TC-06")]
    public void Withdraw_OfZero_IsRejectedAndBalanceUnchanged()
    {
        var account = CreateAccount(10_000);

        Assert.Throws<InvalidAmountException>(() => account.Withdraw(0));
        Assert.Equal(10_000, account.BalanceInCents);
    }

    [Theory]
    [Trait("TC", "TC-06")]
    [InlineData(-1)]
    [InlineData(-200)]
    [InlineData(long.MinValue)]
    public void Withdraw_OfNegativeAmount_IsRejectedAndBalanceUnchanged(long amount)
    {
        var account = CreateAccount(10_000);

        Assert.Throws<InvalidAmountException>(() => account.Withdraw(amount));
        Assert.Equal(10_000, account.BalanceInCents);
    }

    [Theory]
    [Trait("TC", "TC-07")]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(50_000)]
    [InlineData(MaximumInCents)]
    public void SetOverdraftLimit_BetweenZeroAndMaximum_IsSet(long limit)
    {
        var account = CreateAccount();

        account.SetOverdraftLimit(limit);

        Assert.Equal(limit, account.OverdraftLimitInCents);
    }

    [Theory]
    [Trait("TC", "TC-07")]
    [InlineData(0, "Max Mustermann")]
    [InlineData(1, "a")]
    [InlineData(MaximumInCents, "Erika Musterfrau")]
    public void SetOverdraftLimit_OnAnyActiveAccount_IsGranted(long balance, string customerName)
    {
        var account = CreateAccount(balance, customerName);

        account.SetOverdraftLimit(50_000);

        Assert.Equal(50_000, account.OverdraftLimitInCents);
    }

    [Theory]
    [Trait("TC", "TC-07")]
    [InlineData(60_000)]
    [InlineData(40_000)]
    [InlineData(30_000)]
    public void SetOverdraftLimit_RaisedOrLoweredToTheCurrentOverdraft_IsChanged(long newLimit)
    {
        var account = CreateAccountWithLimit(0, 50_000);
        account.Withdraw(30_000);

        account.SetOverdraftLimit(newLimit);

        Assert.Equal(newLimit, account.OverdraftLimitInCents);
    }

    [Theory]
    [Trait("TC", "TC-07")]
    [InlineData(29_999)]
    [InlineData(0)]
    public void SetOverdraftLimit_BelowTheCurrentOverdraft_IsRejectedAndLimitUnchanged(long newLimit)
    {
        var account = CreateAccountWithLimit(0, 50_000);
        account.Withdraw(30_000);

        Assert.Throws<InvalidAmountException>(() => account.SetOverdraftLimit(newLimit));
        Assert.Equal(50_000, account.OverdraftLimitInCents);
    }

    [Theory]
    [Trait("TC", "TC-07")]
    [InlineData(0, -1)]
    [InlineData(10_000, -1)]
    [InlineData(10_000, long.MinValue)]
    public void SetOverdraftLimit_ToNegativeAmount_IsRejectedAndLimitUnchanged(long balance, long newLimit)
    {
        var account = CreateAccountWithLimit(balance, 50_000);

        Assert.Throws<InvalidAmountException>(() => account.SetOverdraftLimit(newLimit));
        Assert.Equal(50_000, account.OverdraftLimitInCents);
    }

    [Theory]
    [Trait("TC", "TC-07")]
    [InlineData(MaximumInCents + 1)]
    [InlineData(long.MaxValue)]
    public void SetOverdraftLimit_AboveMaximum_IsRejectedAndLimitUnchanged(long newLimit)
    {
        var account = CreateAccountWithLimit(0, 50_000);

        Assert.Throws<InvalidAmountException>(() => account.SetOverdraftLimit(newLimit));
        Assert.Equal(50_000, account.OverdraftLimitInCents);
    }

    [Fact]
    [Trait("TC", "TC-08")]
    public void Close_AtZeroBalance_MarksTheAccountClosed()
    {
        var account = CreateAccount();

        account.Close();

        Assert.Equal(AccountStatus.CLOSED, account.Status);
    }

    [Fact]
    [Trait("TC", "TC-08")]
    public void Close_AtZeroBalanceWithOverdraftLimit_MarksTheAccountClosed()
    {
        var account = CreateAccountWithLimit(0, 50_000);

        account.Close();

        Assert.Equal(AccountStatus.CLOSED, account.Status);
    }

    [Theory]
    [Trait("TC", "TC-09")]
    [InlineData(1)]
    [InlineData(500)]
    public void Close_AtPositiveBalance_IsRejectedAndStatusUnchanged(long balance)
    {
        var account = CreateAccount(balance);

        Assert.Throws<AccountNotEmptyException>(() => account.Close());
        Assert.Equal(AccountStatus.ACTIVE, account.Status);
    }

    [Theory]
    [Trait("TC", "TC-09")]
    [InlineData(1)]
    [InlineData(500)]
    public void Close_AtNegativeBalance_IsRejectedAndStatusUnchanged(long overdraft)
    {
        var account = CreateAccountWithLimit(0, 500);
        account.Withdraw(overdraft);

        Assert.Throws<AccountNotEmptyException>(() => account.Close());
        Assert.Equal(AccountStatus.ACTIVE, account.Status);
    }

    [Theory]
    [Trait("TC", "TC-10")]
    [InlineData(1)]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(MaximumInCents + 1)]
    public void Deposit_OnClosedAccount_IsRejectedWhateverTheAmount(long amount)
    {
        var account = CreateClosedAccount();

        Assert.Throws<AccountClosedException>(() => account.Deposit(amount));
        Assert.Equal(0, account.BalanceInCents);
    }

    [Theory]
    [Trait("TC", "TC-10")]
    [InlineData(1)]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(50_001)]
    public void Withdraw_OnClosedAccount_IsRejectedWhateverTheAmount(long amount)
    {
        var account = CreateClosedAccount();

        Assert.Throws<AccountClosedException>(() => account.Withdraw(amount));
        Assert.Equal(0, account.BalanceInCents);
    }

    [Theory]
    [Trait("TC", "TC-10")]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(MaximumInCents + 1)]
    public void SetOverdraftLimit_OnClosedAccount_IsRejectedWhateverTheLimit(long newLimit)
    {
        var account = CreateClosedAccount();

        Assert.Throws<AccountClosedException>(() => account.SetOverdraftLimit(newLimit));
        Assert.Equal(50_000, account.OverdraftLimitInCents);
    }

    [Fact]
    [Trait("TC", "TC-10")]
    public void Close_OnClosedAccount_IsRejected()
    {
        var account = CreateClosedAccount();

        Assert.Throws<AccountClosedException>(() => account.Close());
    }

    [Fact]
    [Trait("TC", "TC-10")]
    public void ClosedAccount_AfterEveryOperation_RemainsClosed()
    {
        var account = CreateClosedAccount();

        Assert.ThrowsAny<DomainException>(() => account.Deposit(1));
        Assert.ThrowsAny<DomainException>(() => account.Withdraw(1));
        Assert.ThrowsAny<DomainException>(() => account.SetOverdraftLimit(1));
        Assert.ThrowsAny<DomainException>(() => account.Close());

        Assert.Equal(AccountStatus.CLOSED, account.Status);
    }

    private static Account CreateAccount(long initialBalance = 0, string customerName = "Max Mustermann") =>
        new(new AccountId("12345678"), customerName, initialBalance);

    private static Account CreateAccountWithLimit(long initialBalance, long overdraftLimit)
    {
        var account = CreateAccount(initialBalance);
        account.SetOverdraftLimit(overdraftLimit);
        return account;
    }

    /// <summary>Closed with an agreed limit of 500.00, so that a withdrawal could only fail on the status.</summary>
    private static Account CreateClosedAccount()
    {
        var account = CreateAccountWithLimit(0, 50_000);
        account.Close();
        return account;
    }
}
