using System.Globalization;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// Unicode decimal digits (Persian ۱۸, Arabic-Indic ١٨, Devanagari १८, ...) as ASCII, so the date and time fields
/// accept a native keyboard's digits and store ASCII text.
/// </summary>
internal static class DecimalDigits
{
    /// <summary>The ASCII digit for <paramref name="c"/>, or null when it isn't a decimal digit.</summary>
    public static char? ToAscii(char c) => CharUnicodeInfo.GetDecimalDigitValue(c) is >= 0 and <= 9 and var value
        ? (char)('0' + value)
        : null;

    /// <summary>Converts <paramref name="text"/> to ASCII digits; false when any character isn't a decimal digit.</summary>
    public static bool TryToAscii(string text, out string ascii)
    {
        foreach (var c in text)
        {
            if (ToAscii(c) is null)
            {
                ascii = text;
                return false;
            }
        }

        ascii = string.Create(text.Length, text, static (span, source) =>
        {
            for (var i = 0; i < span.Length; i++)
            {
                span[i] = ToAscii(source[i])!.Value;
            }
        });
        return true;
    }
}
