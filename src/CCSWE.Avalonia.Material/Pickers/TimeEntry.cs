namespace CCSWE.Avalonia.Material;

/// <param name="Accepted">False when the edit isn't at most two digits; the field reverts it.</param>
/// <param name="Time">The new time, or the old one when the edit is rejected or out of range.</param>
/// <param name="Error">What the field shows as its error.</param>
/// <param name="AdvanceToMinute">Move focus to the minute field.</param>
internal readonly record struct TimeEntry(bool Accepted, TimeModel Time, TimeInputError Error, bool AdvanceToMinute);
