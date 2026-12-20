namespace CCSWE.Avalonia.Material;

/// <summary>A month laid out on the 6×7 grid M3 always shows.</summary>
internal readonly record struct CalendarMonth(DateOnly Start, int DayCount, int LeadingBlanks)
{
    public const int CellCount = Rows * Columns;
    public const int Columns = 7;
    public const int Rows = 6;

    /// <summary>The date in a grid cell, or null for a blank cell before or after the month.</summary>
    public DateOnly? DateAt(int cell)
    {
        var day = cell - LeadingBlanks;
        return day >= 0 && day < DayCount ? Start.AddDays(day) : null;
    }
}
