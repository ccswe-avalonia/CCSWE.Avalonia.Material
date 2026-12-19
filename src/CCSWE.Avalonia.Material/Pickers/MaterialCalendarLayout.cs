using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

/// <summary>How <see cref="MaterialCalendar"/> lays out its header and month and year choices.</summary>
[PublicAPI]
public enum MaterialCalendarLayout
{
    /// <summary>
    /// The modal date picker's layout: a month-year button that opens a grid of years, with previous and next month
    /// buttons.
    /// </summary>
    Modal,

    /// <summary>The docked date picker's layout: month and year menu buttons, each between previous and next buttons.</summary>
    Docked,
}
