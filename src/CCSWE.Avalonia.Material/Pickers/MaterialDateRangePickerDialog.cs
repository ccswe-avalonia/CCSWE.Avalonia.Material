using Avalonia;
using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

/// <summary>Shows the M3 date range picker from code.</summary>
[PublicAPI]
public static class MaterialDateRangePickerDialog
{
    /// <summary>
    /// Shows the date range picker over <paramref name="owner"/>'s window (full-screen in a compact window) and returns
    /// the range confirmed with OK or Save, or null when it's cancelled: Cancel, Close, Esc, Back, a scrim tap,
    /// <paramref name="cancellationToken"/>, or the owner leaving the visual tree. OK and Save need both dates.
    /// </summary>
    /// <exception cref="InvalidOperationException"><paramref name="owner"/> isn't in a window.</exception>
    public static Task<MaterialDateRange?> ShowAsync(Visual owner, MaterialDateRangePickerOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var content = new DateRangePickerContent(options ?? new MaterialDateRangePickerOptions());
        return DialogHost.ShowAsync<MaterialDateRange>(owner, content, () => content.Selection, cancellationToken);
    }
}
