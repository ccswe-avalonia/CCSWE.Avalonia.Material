using System;
using System.Globalization;
using Avalonia.Data.Converters;
using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// Shortens a weekday name from <see cref="DateTimeFormatInfo.ShortestDayNames"/> of the current culture to its
/// first text element (user-perceived character) for M3's one-letter weekday labels, e.g. "Su" to "S". Names are
/// kept whole when shortening would give three or more days the same label (e.g. Vietnamese "T2".."T7"). Anything
/// that isn't a non-empty string converts to an empty string.
/// </summary>
[PublicAPI]
public sealed class NarrowDayNameConverter : IValueConverter
{
    public static NarrowDayNameConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string { Length: > 0 } text)
        {
            return string.Empty;
        }

        var first = FirstTextElement(text);
        if (first.Length == text.Length || !CanShorten(CultureInfo.CurrentCulture.DateTimeFormat.ShortestDayNames))
        {
            return text;
        }

        return new string(first);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    private static bool CanShorten(string[] dayNames)
    {
        foreach (var name in dayNames)
        {
            var first = FirstTextElement(name);
            var count = 0;

            foreach (var other in dayNames)
            {
                if (FirstTextElement(other).SequenceEqual(first) && ++count > 2)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static ReadOnlySpan<char> FirstTextElement(string text) =>
        text.AsSpan(0, StringInfo.GetNextTextElementLength(text.AsSpan()));
}
