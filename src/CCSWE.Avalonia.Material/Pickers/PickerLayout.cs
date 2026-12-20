using Avalonia;
using Avalonia.Controls;

namespace CCSWE.Avalonia.Material;

/// <summary>The picker dialogs' shared layout rules.</summary>
internal static class PickerLayout
{
    /// <summary>
    /// Whether the dialog host's <paramref name="viewport"/> calls for the landscape layout: wider than tall, at least
    /// <paramref name="minWidthKey"/> wide and shorter than <paramref name="maxHeightKey"/> (resource keys).
    /// </summary>
    public static bool IsLandscape(Control control, Size viewport, string minWidthKey, string maxHeightKey) =>
        viewport.Height > 0 && viewport.Width > viewport.Height
        && control.TryFindResource(minWidthKey, out var min) && min is double minWidth && viewport.Width >= minWidth
        && IsShorter(control, viewport, maxHeightKey);

    /// <summary>Whether <paramref name="viewport"/> is shorter than <paramref name="maxHeightKey"/> (a resource key).</summary>
    public static bool IsShorter(Control control, Size viewport, string maxHeightKey) =>
        control.TryFindResource(maxHeightKey, out var max) && max is double maxHeight && viewport.Height < maxHeight;
}
