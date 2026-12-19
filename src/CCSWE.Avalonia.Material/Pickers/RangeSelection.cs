namespace CCSWE.Avalonia.Material;

/// <summary>A date range being picked: a start, then an end on or after it.</summary>
internal readonly record struct RangeSelection(DateOnly? Start, DateOnly? End)
{
    public bool IsValid => Start is not { } start || End is not { } end || start <= end;

    /// <summary>Whether <paramref name="date"/> lies strictly between a complete range's ends (the ends excluded).</summary>
    public bool IsBetween(DateOnly date) => Start is { } start && End is { } end && date > start && date < end;

    /// <summary>
    /// The selection after a tap on <paramref name="date"/>, as Compose's <c>updateDateSelection</c>: with no start
    /// or a complete range it starts again; on or after the start it sets the end; before the start it moves the
    /// start.
    /// </summary>
    public RangeSelection Select(DateOnly date) =>
        Start is { } start && End is null && date >= start
            ? this with { End = date }
            : new RangeSelection(date, null);
}
