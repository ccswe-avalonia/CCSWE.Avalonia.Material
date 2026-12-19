using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

/// <summary>What <see cref="MaterialDatePickerDialog"/> shows and which dates it accepts.</summary>
[PublicAPI]
public sealed record MaterialDatePickerOptions
{
    /// <summary>The month shown first; by default the selected date's month, else the current month.</summary>
    public DateOnly? DisplayDate { get; init; }

    /// <summary>The mode the dialog opens in.</summary>
    public MaterialDateInputMode InputMode { get; init; }

    /// <summary>Returns whether a date can be picked; null allows every date in range.</summary>
    public Func<DateOnly, bool>? IsDateSelectable { get; init; }

    /// <summary>Returns whether a year can be picked; null allows every year in range.</summary>
    public Func<int, bool>? IsYearSelectable { get; init; }

    /// <summary>The last date that can be picked.</summary>
    public DateOnly? MaxDate { get; init; }

    /// <summary>The first date that can be picked.</summary>
    public DateOnly? MinDate { get; init; }

    /// <summary>The date selected when the dialog opens.</summary>
    public DateOnly? SelectedDate { get; init; }

    /// <summary>The dialog's title; null for "Select date".</summary>
    public string? Title { get; init; }
}
