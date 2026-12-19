using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

/// <summary>A date range picked with <see cref="MaterialDateRangePickerDialog"/>: <see cref="Start"/> on or before <see cref="End"/>.</summary>
/// <param name="Start">The first day of the range.</param>
/// <param name="End">The last day of the range.</param>
[PublicAPI]
public readonly record struct MaterialDateRange(DateOnly Start, DateOnly End);
