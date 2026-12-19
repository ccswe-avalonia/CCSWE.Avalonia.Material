using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// The weekday labels above a month grid, from the culture's first day of the week: narrow names
/// (<see cref="NarrowDayNameConverter.Shorten(IReadOnlyList{string})"/>), each named with the full day name.
/// </summary>
internal sealed class WeekdayRow : UniformGrid
{
    public WeekdayRow() => Columns = 7;

    /// <summary>Fills the row from <paramref name="model"/>'s culture.</summary>
    public void Fill(CalendarModel model)
    {
        Children.Clear();
        var labels = NarrowDayNameConverter.Shorten(model.WeekdayNames);
        for (var i = 0; i < labels.Length; i++)
        {
            var label = new TextBlock { Text = labels[i] };
            AutomationProperties.SetName(label, model.Format.DayNames[((int)model.FirstDayOfWeek + i) % 7]);
            Children.Add(label);
        }
    }
}
