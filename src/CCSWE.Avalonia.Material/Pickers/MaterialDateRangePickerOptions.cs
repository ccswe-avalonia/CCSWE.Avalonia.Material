using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

/// <summary>What <see cref="MaterialDateRangePickerDialog"/> shows and which dates it accepts.</summary>
[PublicAPI]
public sealed record MaterialDateRangePickerOptions
{
    /// <summary>The month the list opens on when there's no start date; by default the current month.</summary>
    public DateOnly? DisplayDate { get; init; }

    /// <summary>The mode the dialog opens in.</summary>
    public MaterialDateInputMode InputMode { get; init; }

    /// <summary>Returns whether a date can be picked; null allows every date in range.</summary>
    public Func<DateOnly, bool>? IsDateSelectable { get; init; }

    /// <summary>The last date that can be picked.</summary>
    public DateOnly? MaxDate { get; init; }

    /// <summary>The first date that can be picked.</summary>
    public DateOnly? MinDate { get; init; }

    /// <summary>The range's end when the dialog opens; ignored without <see cref="SelectedStartDate"/>.</summary>
    public DateOnly? SelectedEndDate { get; init; }

    /// <summary>The range's start when the dialog opens.</summary>
    public DateOnly? SelectedStartDate { get; init; }

    /// <summary>The dialog's title; null for "Select dates".</summary>
    public string? Title { get; init; }
}
