using Avalonia.Controls;
using Avalonia.Automation;
using Avalonia.Controls.Metadata;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// A day in <see cref="MonthGrid"/>. In a range picker's grid it also carries <c>:range</c> and the range states the
/// day theme keys on: <c>:in-range</c> between the ends, and <c>:range-start</c> / <c>:range-end</c> on the ends of
/// a range longer than a day.
/// </summary>
[PseudoClasses(InRangePseudoClass, RangePseudoClass, RangeEndPseudoClass, RangeStartPseudoClass)]
internal sealed class MonthGridDay : CalendarCell
{
    public const string InRangePseudoClass = ":in-range";
    public const string RangeEndPseudoClass = ":range-end";
    public const string RangePseudoClass = ":range";
    public const string RangeStartPseudoClass = ":range-start";

    public DateOnly? Date { get; set; }

    /// <summary>Sets the range states and the day's <paramref name="helpText"/> ("Start date", "End date", "In range").</summary>
    public void SetRangeState(bool inRange, bool rangeStart, bool rangeEnd, string? helpText)
    {
        PseudoClasses.Set(RangePseudoClass, true);
        PseudoClasses.Set(InRangePseudoClass, inRange);
        PseudoClasses.Set(RangeStartPseudoClass, rangeStart);
        PseudoClasses.Set(RangeEndPseudoClass, rangeEnd);
        AutomationProperties.SetHelpText(this, helpText);
    }
}
