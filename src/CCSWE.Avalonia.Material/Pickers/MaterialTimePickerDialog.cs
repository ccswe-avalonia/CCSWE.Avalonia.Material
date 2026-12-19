using Avalonia;
using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

/// <summary>Shows the M3 time picker from code.</summary>
[PublicAPI]
public static class MaterialTimePickerDialog
{
    /// <summary>
    /// Shows the time picker over <paramref name="owner"/>'s window and returns the time confirmed with OK, or null when
    /// it's cancelled: Cancel, Esc, Back, a scrim tap, <paramref name="cancellationToken"/>, or the owner leaving the
    /// visual tree.
    /// </summary>
    /// <exception cref="InvalidOperationException"><paramref name="owner"/> isn't in a window.</exception>
    public static Task<TimeOnly?> ShowAsync(Visual owner, MaterialTimePickerOptions? options = null, CancellationToken cancellationToken = default)
    {
        var content = new TimePickerContent(options ?? new MaterialTimePickerOptions());
        return DialogHost.ShowAsync<TimeOnly>(owner, content, () => content.Selection, cancellationToken);
    }
}
