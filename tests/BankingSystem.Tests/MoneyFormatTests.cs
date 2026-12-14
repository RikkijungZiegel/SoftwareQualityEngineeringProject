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

    [Theory]
    [Trait("TC", "TC-14")]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("-")]
    [InlineData("25")]
    [InlineData("25,")]
    [InlineData("25,5")]
    [InlineData("25,555")]
    [InlineData(",50")]
    [InlineData("-,50")]
    [InlineData("25;00")]
    [InlineData("1.000,00")]
    [InlineData("2 5,00")]
    [InlineData("abc")]
    [InlineData("ab,00")]
    [InlineData("25,ab")]
    [InlineData("25,-5")]
    [InlineData("--5,00")]
    [InlineData("+25,00")]
    [InlineData("\uFF12\uFF15,00")]
    public void TryParseCents_OfMalformedInput_IsRejected(string input)
    {
        Assert.False(MoneyFormat.TryParseCents(input, out var cents));
        Assert.Equal(0, cents);
    }

    [Theory]
    [Trait("TC", "TC-14")]
    [InlineData("92233720368547758,07", long.MaxValue)]
    [InlineData("-92233720368547758,08", long.MinValue)]
    public void TryParseCents_AtTheEndOfTheRepresentableRange_YieldsTheCents(string input, long expected)
    {
        Assert.True(MoneyFormat.TryParseCents(input, out var cents));
        Assert.Equal(expected, cents);
    }

    /// <summary>Each step of the conversion can overflow: the addition, the multiplication, the parse.</summary>
    /// <remarks>Unguarded, 184467440737095541,16 wraps round to exactly 2500 cents.</remarks>
    [Theory]
    [Trait("TC", "TC-14")]
    [InlineData("92233720368547758,08")]
    [InlineData("-92233720368547758,09")]
    [InlineData("92233720368547759,00")]
    [InlineData("-92233720368547759,00")]
    [InlineData("184467440737095541,16")]
    [InlineData("9223372036854775808,00")]
    [InlineData("99999999999999999999,00")]
    public void TryParseCents_BeyondTheRepresentableRange_IsRejected(string input)
    {
        Assert.False(MoneyFormat.TryParseCents(input, out var cents));
        Assert.Equal(0, cents);
    }

    [Theory]
    [Trait("TC", "TC-15")]
    [InlineData(0, "0,00")]
    [InlineData(1, "0,01")]
    [InlineData(10, "0,10")]
    [InlineData(99, "0,99")]
    [InlineData(100, "1,00")]
    [InlineData(2_500, "25,00")]
    [InlineData(15_025, "150,25")]
    [InlineData(1_000_000_000_000, "10000000000,00")]
    public void Format_OfAnAmount_ShowsTwoDecimals(long cents, string expected)
    {
        Assert.Equal(expected, MoneyFormat.Format(cents));
    }

    [Theory]
    [Trait("TC", "TC-15")]
    [InlineData(-1, "-0,01")]
    [InlineData(-50, "-0,50")]
    [InlineData(-30_000, "-300,00")]
    [InlineData(-30_005, "-300,05")]
    [InlineData(long.MinValue, "-92233720368547758,08")]
    public void Format_OfANegativeAmount_ShowsOneLeadingSign(long cents, string expected)
    {
        Assert.Equal(expected, MoneyFormat.Format(cents));
    }
}
