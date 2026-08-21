namespace BookLending.Application.Common;

/// <summary>
/// ISBN check-digit arithmetic. Rejecting a mistyped ISBN at the door is worth the twenty lines:
/// the alternative is a catalogue full of numbers that look plausible and match nothing.
/// </summary>
public static class Isbn
{
    /// <summary>Whether the value is a well-formed ISBN-10 or ISBN-13, separators allowed.</summary>
    public static bool IsValid(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var digits = value.Replace("-", string.Empty).Replace(" ", string.Empty).ToUpperInvariant();

        return digits.Length switch
        {
            10 => IsValidIsbn10(digits),
            13 => IsValidIsbn13(digits),
            _ => false
        };
    }

    /// <summary>Digits weighted 10 down to 1, summed modulo 11. The final digit may be X, meaning ten.</summary>
    private static bool IsValidIsbn10(string digits)
    {
        var sum = 0;

        for (var i = 0; i < 9; i++)
        {
            if (!char.IsAsciiDigit(digits[i]))
            {
                return false;
            }

            sum += (digits[i] - '0') * (10 - i);
        }

        var last = digits[9];
        if (last == 'X')
        {
            sum += 10;
        }
        else if (char.IsAsciiDigit(last))
        {
            sum += last - '0';
        }
        else
        {
            return false;
        }

        return sum % 11 == 0;
    }

    /// <summary>Digits weighted alternately 1 and 3, summed modulo 10.</summary>
    private static bool IsValidIsbn13(string digits)
    {
        var sum = 0;

        for (var i = 0; i < 13; i++)
        {
            if (!char.IsAsciiDigit(digits[i]))
            {
                return false;
            }

            sum += (digits[i] - '0') * (i % 2 == 0 ? 1 : 3);
        }

        return sum % 10 == 0;
    }
}
