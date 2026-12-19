using System;
using System.Collections.Generic;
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

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string { Length: > 0 } text
            ? Shorten(text, CanShorten(CultureInfo.CurrentCulture.DateTimeFormat.ShortestDayNames))
            : string.Empty;

    /// <summary>Shortens each of a week's day names, under the same rule as <see cref="Convert"/>.</summary>
    internal static string[] Shorten(IReadOnlyList<string> dayNames)
    {
        var canShorten = CanShorten(dayNames);
        var labels = new string[dayNames.Count];
        for (var i = 0; i < labels.Length; i++)
        {
            labels[i] = Shorten(dayNames[i], canShorten);
        }

        return labels;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    private static bool CanShorten(IReadOnlyList<string> dayNames)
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

    private static string Shorten(string text, bool canShorten)
    {
        if (text.Length == 0 || !canShorten)
        {
            return text;
        }

        var first = FirstTextElement(text);
        return first.Length == text.Length ? text : new string(first);
    }

    private static ReadOnlySpan<char> FirstTextElement(string text) =>
        text.AsSpan(0, StringInfo.GetNextTextElementLength(text.AsSpan()));
}
