using BankingSystem.Cli;

namespace BankingSystem.Tests;

public sealed class MoneyFormatTests
{
    [Theory]
    [Trait("TC", "TC-13")]
    [InlineData("25,00", 2_500)]
    [InlineData("25.00", 2_500)]
    [InlineData("0,00", 0)]
    [InlineData("0,01", 1)]
    [InlineData("0.10", 10)]
    [InlineData("150,25", 15_025)]
    [InlineData("10000000000,00", 1_000_000_000_000)]
    [InlineData(" 25,00 ", 2_500)]
    public void TryParseCents_WithEitherSeparator_YieldsTheCents(string input, long expected)
    {
        Assert.True(MoneyFormat.TryParseCents(input, out var cents));
        Assert.Equal(expected, cents);
    }

    [Theory]
    [Trait("TC", "TC-13")]
    [InlineData("-5,00", -500)]
    [InlineData("-2.05", -205)]
    [InlineData("-0,50", -50)]
    public void TryParseCents_OfANegativeAmount_YieldsNegativeCents(string input, long expected)
    {
        Assert.True(MoneyFormat.TryParseCents(input, out var cents));
        Assert.Equal(expected, cents);
    }
}
