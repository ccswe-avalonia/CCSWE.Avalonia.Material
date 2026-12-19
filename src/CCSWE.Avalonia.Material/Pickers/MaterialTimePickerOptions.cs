using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

/// <summary>Settings for <see cref="MaterialTimePickerDialog.ShowAsync"/>.</summary>
[PublicAPI]
public sealed record MaterialTimePickerOptions
{
    /// <summary>The mode the picker opens in.</summary>
    public MaterialTimeInputMode InputMode { get; init; }

    /// <summary>Show a 24-hour clock; null follows the current culture.</summary>
    public bool? Is24Hour { get; init; }

    /// <summary>The time the picker starts on; null starts on midnight, as Compose does.</summary>
    public TimeOnly? SelectedTime { get; init; }

    /// <summary>The dialog's title; null uses "Select Time" or "Enter Time".</summary>
    public string? Title { get; init; }
}
