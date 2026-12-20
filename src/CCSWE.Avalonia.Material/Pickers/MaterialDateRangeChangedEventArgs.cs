using Avalonia.Interactivity;
using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

/// <summary>Arguments for <see cref="MaterialDateRangePicker.SelectedRangeChanged"/>: both dates before and after.</summary>
[PublicAPI]
public class MaterialDateRangeChangedEventArgs(
    RoutedEvent routedEvent,
    DateOnly? oldStartDate,
    DateOnly? oldEndDate,
    DateOnly? newStartDate,
    DateOnly? newEndDate) : RoutedEventArgs(routedEvent)
{
    /// <summary>The end date after the change.</summary>
    public DateOnly? NewEndDate { get; } = newEndDate;

    /// <summary>The start date after the change.</summary>
    public DateOnly? NewStartDate { get; } = newStartDate;

    /// <summary>The end date before the change.</summary>
    public DateOnly? OldEndDate { get; } = oldEndDate;

    /// <summary>The start date before the change.</summary>
    public DateOnly? OldStartDate { get; } = oldStartDate;
}
