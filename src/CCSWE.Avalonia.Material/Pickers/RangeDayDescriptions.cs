namespace CCSWE.Avalonia.Material;

/// <summary>The help text a range's days carry for screen readers (Compose's <c>dayContentDescription</c>).</summary>
/// <param name="Start">The start's: "Start date".</param>
/// <param name="End">The end's: "End date".</param>
/// <param name="InRange">The days between: "In range".</param>
internal readonly record struct RangeDayDescriptions(string? Start, string? End, string? InRange);
