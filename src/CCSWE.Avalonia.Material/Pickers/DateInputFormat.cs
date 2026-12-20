using System.Globalization;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// The typed-date format from the culture's short date: two-digit day and month, four-digit year, one delimiter
/// (Compose's <c>datePatternAsInputFormat</c>). The field holds digits only and shows the delimiters.
/// </summary>
internal sealed record DateInputFormat(string Pattern, char Delimiter)
{
    public const int DigitCount = 8;

    private static readonly DateInputFormat Fallback = new("MM/dd/yyyy", '/');

    /// <summary>The pattern without delimiters, for parsing the digits.</summary>
    public string DigitPattern { get; } = Pattern.Replace(Delimiter.ToString(), string.Empty);

    /// <summary>The placeholder text, e.g. <c>MM/DD/YYYY</c>.</summary>
    public string Placeholder { get; } = Pattern.ToUpperInvariant();

    /// <summary>
    /// Copies up to <paramref name="digits"/>.Length ASCII digits from <paramref name="text"/> and returns how many
    /// digits the text holds.
    /// </summary>
    public static int ExtractDigits(ReadOnlySpan<char> text, Span<char> digits)
    {
        var count = 0;
        foreach (var c in text)
        {
            if (DecimalDigits.ToAscii(c) is not { } digit)
            {
                continue;
            }

            if (count < digits.Length)
            {
                digits[count] = digit;
            }

            count++;
        }

        return count;
    }

    /// <summary>The digits of <paramref name="date"/> in this format, for the field's text.</summary>
    public string FormatDigits(DateOnly date) => date.ToString(DigitPattern, CultureInfo.InvariantCulture);

    /// <summary>
    /// Inserts the delimiters into typed digits as Compose's <c>DateOutputTransformation</c> does: each delimiter
    /// appears once the digits before it are complete.
    /// </summary>
    public string FormatInput(ReadOnlySpan<char> digits)
    {
        var first = Pattern.IndexOf(Delimiter);
        var second = Pattern.LastIndexOf(Delimiter);
        Span<char> buffer = stackalloc char[Pattern.Length];
        var length = 0;

        foreach (var digit in digits[..Math.Min(digits.Length, DigitCount)])
        {
            buffer[length++] = digit;
            if (length == first || length == second)
            {
                buffer[length++] = Delimiter;
            }
        }

        return buffer[..length].ToString();
    }

    public static DateInputFormat FromPattern(string shortDatePattern)
    {
        // Keep d, M, y and the delimiters; each field run becomes dd, MM or yyyy.
        Span<char> buffer = stackalloc char[shortDatePattern.Length * 4 + 1];
        var length = 0;
        var span = shortDatePattern.AsSpan();

        for (var i = 0; i < span.Length;)
        {
            var c = span[i];
            var run = 1;
            while (i + run < span.Length && span[i + run] == c)
            {
                run++;
            }

            if (c is 'd' or 'M' or 'y')
            {
                // "My" (Kako) gets a delimiter, as in Compose.
                if (c == 'y' && length > 0 && buffer[length - 1] == 'M')
                {
                    buffer[length++] = '/';
                }

                var width = c == 'y' ? 4 : 2;
                buffer.Slice(length, width).Fill(c);
                length += width;
            }
            else if (c is '/' or '-' or '.')
            {
                buffer.Slice(length, run).Fill(c);
                length += run;
            }

            i += run;
        }

        var pattern = buffer[..length].TrimEnd('.');
        var first = pattern.IndexOfAny('/', '-', '.');
        if (first < 0)
        {
            return Fallback;
        }

        var delimiter = pattern[first];
        var second = pattern.LastIndexOf(delimiter);
        var valid = pattern.Length == 10
                    && second > first
                    && pattern.Count(delimiter) == 2
                    && IsField(pattern[..first]) && IsField(pattern[(first + 1)..second]) && IsField(pattern[(second + 1)..])
                    && pattern.IndexOf("dd") >= 0 && pattern.IndexOf("MM") >= 0;

        return valid ? new DateInputFormat(pattern.ToString(), delimiter) : Fallback;

        static bool IsField(ReadOnlySpan<char> part) => part is "dd" or "MM" or "yyyy";
    }
}
