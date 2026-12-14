using System.Globalization;

namespace BankingSystem.Cli;

/// <summary>Converts between amounts as a clerk types and reads them, and cents.</summary>
/// <remarks>Implements REQ-033, REQ-034, REQ-035. Integer arithmetic only.</remarks>
public static class MoneyFormat
{
    private const int DecimalDigits = 2;

    /// <summary>
    /// Reads euros and cents with exactly two decimals, separated by <c>,</c> or <c>.</c>. A leading
    /// <c>-</c> is accepted, so that the domain rejects a negative amount with the exception for it.
    /// An amount whose cents do not fit a <c>long</c> is rejected like a malformed one.
    /// </summary>
    public static bool TryParseCents(string input, out long cents)
    {
        cents = 0;

        var text = input.Trim();
        var isNegative = text.StartsWith('-');
        var unsigned = isNegative ? text[1..] : text;
        var separator = unsigned.Length - DecimalDigits - 1;
        if (separator < 1 || unsigned[separator] is not (',' or '.'))
        {
            return false;
        }

        var euroDigits = unsigned[..separator];
        var centDigits = unsigned[(separator + 1)..];
        if (!euroDigits.All(char.IsAsciiDigit) || !centDigits.All(char.IsAsciiDigit))
        {
            return false;
        }

        try
        {
            var euros = long.Parse(euroDigits, CultureInfo.InvariantCulture);
            var fraction = long.Parse(centDigits, CultureInfo.InvariantCulture);
            cents = checked(isNegative ? -euros * 100 - fraction : euros * 100 + fraction);
            return true;
        }
        catch (OverflowException)
        {
            return false;
        }
    }

    /// <summary>Shows cents as euros with two decimals and <c>,</c> as the separator.</summary>
    public static string Format(long cents)
    {
        // The sign is written separately: below one euro the quotient is 0 and would lose it.
        var sign = cents < 0 ? "-" : "";
        var euros = Math.Abs(cents / 100);
        var fraction = Math.Abs(cents % 100);
        return string.Create(CultureInfo.InvariantCulture, $"{sign}{euros},{fraction:D2}");
    }
}
