using Avalonia.Controls;

namespace CCSWE.Avalonia.Material;

/// <summary>A month in <see cref="RangeCalendar"/>'s list: its title (Compose's month subhead) above its <see cref="MonthGrid"/>.</summary>
internal sealed class RangeMonth : StackPanel
{
    public RangeMonth(CalendarModel model, DateOnly month, RangeSelection selection, string? todayDescription, string? inRangeDescription)
    {
        Month = month;
        Children.Add(new TextBlock { Text = model.FormatMonthTitle(month), Classes = { "TitleSmall" } });
        Grid = new MonthGrid(model, model.GetMonth(month.Year, month.Month), null, todayDescription);
        Grid.SetRange(selection, inRangeDescription);
        Children.Add(Grid);
    }

    public MonthGrid Grid { get; }

    /// <summary>The month's first day.</summary>
    public DateOnly Month { get; }
}
