using Avalonia;
using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

/// <summary>Shows the M3 modal date picker from code.</summary>
[PublicAPI]
public static class MaterialDatePickerDialog
{
    /// <summary>
    /// Shows the modal date picker over <paramref name="owner"/>'s window and returns the date confirmed with OK, or
    /// null when it's cancelled: Cancel, Esc, Back, a scrim tap, <paramref name="cancellationToken"/>, or the owner
    /// leaving the visual tree.
    /// </summary>
    /// <exception cref="InvalidOperationException"><paramref name="owner"/> isn't in a window.</exception>
    public static Task<DateOnly?> ShowAsync(Visual owner, MaterialDatePickerOptions? options = null, CancellationToken cancellationToken = default)
    {
        var content = new DatePickerContent(options ?? new MaterialDatePickerOptions());
        return DialogHost.ShowAsync(owner, content, () => content.Selection, cancellationToken);
    }
}
