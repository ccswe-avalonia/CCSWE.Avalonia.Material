namespace CCSWE.Avalonia.Material;

/// <param name="Date">The parsed date, or null when the input is incomplete or doesn't parse.</param>
/// <param name="Error">What the field shows as its error.</param>
internal readonly record struct DateInputResult(DateOnly? Date, DateInputError Error);
