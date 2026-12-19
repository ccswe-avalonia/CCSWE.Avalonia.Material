using System.Globalization;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// The time rules shared by the time pickers, ported from Compose Material 3: 12/24-hour display, the clock dial's
/// values and angles, and typed input. Dial angles are radians clockwise from 12 o'clock.
/// </summary>
/// <param name="Hour">The hour, 0–23.</param>
/// <param name="Minute">The minute, 0–59.</param>
/// <param name="Is24Hour">Show and enter hours 0–23 rather than 1–12 with AM/PM.</param>
internal readonly record struct TimeModel(int Hour, int Minute, bool Is24Hour)
{
    private const double HourStep = Math.Tau / 12;
    private const double MinuteStep = Math.Tau / 60;

    /// <summary>The hour as shown: 0–23, or 1–12 in 12-hour mode.</summary>
    public int DisplayHour => Is24Hour ? Hour : Hour % 12 == 0 ? 12 : Hour % 12;

    public double HourAngle => Hour % 12 * HourStep;

    /// <summary>The hour labels of the 12-hour dial and the outer ring of the 24-hour dial (12 at the top).</summary>
    public static ReadOnlySpan<int> Hours => [12, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11];

    /// <summary>The 24-hour dial's inner ring: 12–23, 12 at the top.</summary>
    public static ReadOnlySpan<int> InnerHours => [12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23];

    /// <summary>On the 24-hour dial the selected hour sits on the inner ring.</summary>
    public bool IsHourOnInnerRing => Is24Hour && IsPm;

    public bool IsPm => Hour >= 12;

    public double MinuteAngle => Minute * MinuteStep;

    public static ReadOnlySpan<int> Minutes => [0, 5, 10, 15, 20, 25, 30, 35, 40, 45, 50, 55];

    /// <summary>The 24-hour dial's outer ring: 0–11, 0 at the top.</summary>
    public static ReadOnlySpan<int> OuterHours => [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11];

    public TimeOnly Time => new(Hour, Minute);

    /// <summary>Radians clockwise from 12 o'clock of a point relative to the dial's center (y down).</summary>
    public static double AngleFromPoint(double dx, double dy)
    {
        var angle = Math.Atan2(dx, -dy);
        return angle < 0 ? angle + Math.Tau : angle;
    }

    /// <summary>
    /// Typed hour text, by Compose's <c>TimeInputTransformation</c> rules. Text that isn't at most two digits is
    /// rejected; a digit typed into a full field replaces the digit at the caret, or starts the field over at its
    /// end, before calling. An out-of-range hour keeps the time and reports an error. In 12-hour mode the period is kept and
    /// 00 is out of range, as the error text says; a lone 0 waits for the second digit.
    /// </summary>
    /// <param name="text">The hour field's text after the edit.</param>
    /// <param name="typedDigit">The edit inserted text, rather than deleting.</param>
    public TimeEntry EnterHour(ReadOnlySpan<char> text, bool typedDigit)
    {
        if (text.IsEmpty)
        {
            return new TimeEntry(true, this with { Hour = IsPm && !Is24Hour ? 12 : 0 }, TimeInputError.None, false);
        }

        if (!TryParseTwoDigits(text, out var value))
        {
            return new TimeEntry(false, this, TimeInputError.None, false);
        }

        int hour;
        if (Is24Hour)
        {
            if (value > 23)
            {
                return new TimeEntry(true, this, TimeInputError.Hour24, false);
            }

            hour = value;
        }
        else
        {
            if (text is "0")
            {
                return new TimeEntry(true, this, TimeInputError.None, false);
            }

            if (value is < 1 or > 12)
            {
                return new TimeEntry(true, this, TimeInputError.Hour, false);
            }

            hour = value % 12 + (IsPm ? 12 : 0);
        }

        var advance = text.Length == 2 || (typedDigit && !Is24Hour && value >= 2);
        return new TimeEntry(true, this with { Hour = hour }, TimeInputError.None, advance);
    }

    public TimeEntry EnterMinute(ReadOnlySpan<char> text)
    {
        if (text.IsEmpty)
        {
            return new TimeEntry(true, this with { Minute = 0 }, TimeInputError.None, false);
        }

        if (!TryParseTwoDigits(text, out var value))
        {
            return new TimeEntry(false, this, TimeInputError.None, false);
        }

        return value > 59
            ? new TimeEntry(true, this, TimeInputError.Minute, false)
            : new TimeEntry(true, this with { Minute = value }, TimeInputError.None, false);
    }

    /// <summary>
    /// Formats a time as the field shows it: the culture's short time pattern, or, when <paramref name="is24Hour"/>
    /// overrides the culture, <c>HH:mm</c> or <c>h:mm tt</c>.
    /// </summary>
    public static string Format(TimeOnly time, bool? is24Hour, CultureInfo culture)
    {
        var pattern = culture.DateTimeFormat.ShortTimePattern;
        if (is24Hour is { } twentyFour && twentyFour != Uses24Hour(culture))
        {
            pattern = twentyFour ? "HH:mm" : "h:mm tt";
        }

        return time.ToString(pattern, culture);
    }

    public static TimeModel From(TimeOnly time, bool is24Hour) => new(time.Hour, time.Minute, is24Hour);

    /// <summary>The hour <paramref name="delta"/> steps away, wrapping; in 12-hour mode the period is kept.</summary>
    public TimeModel StepHour(int delta) => Is24Hour
        ? this with { Hour = Wrap(Hour + delta, 24) }
        : this with { Hour = Wrap(Hour % 12 + delta, 12) + (IsPm ? 12 : 0) };

    /// <summary>The minute <paramref name="delta"/> steps away, wrapping.</summary>
    public TimeModel StepMinute(int delta) => this with { Minute = Wrap(Minute + delta, 60) };

    private static bool TryParseTwoDigits(ReadOnlySpan<char> text, out int value)
    {
        value = 0;
        if (text.Length > 2)
        {
            return false;
        }

        foreach (var c in text)
        {
            if (!char.IsAsciiDigit(c))
            {
                return false;
            }

            value = value * 10 + (c - '0');
        }

        return true;
    }

    /// <summary>Whether the culture's short time pattern uses a 24-hour clock.</summary>
    public static bool Uses24Hour(CultureInfo culture) => culture.DateTimeFormat.ShortTimePattern.Contains('H');

    /// <summary>
    /// The time after a tap or drag on the hour dial. A tap snaps to the nearest hour as a drag does. On the 24-hour
    /// dial a point closer to the center than <paramref name="innerRingBoundary"/> picks the inner ring (12–23),
    /// as Compose's <c>moveSelector</c> does; on the 12-hour dial the period is kept.
    /// </summary>
    public TimeModel WithHourAt(double dx, double dy, double innerRingBoundary)
    {
        var index = (int)Math.Round(AngleFromPoint(dx, dy) / HourStep) % 12;
        var pm = Is24Hour ? Math.Sqrt(dx * dx + dy * dy) < innerRingBoundary : IsPm;
        return this with { Hour = index + (pm ? 12 : 0) };
    }

    /// <summary>The time after a tap (snaps to 5 minutes) or a drag (snaps to 1) on the minute dial.</summary>
    public TimeModel WithMinuteAt(double dx, double dy, bool tap)
    {
        var step = tap ? 5 : 1;
        var minute = (int)Math.Round(AngleFromPoint(dx, dy) / MinuteStep / step) * step % 60;
        return this with { Minute = minute };
    }

    /// <summary>The time with the AM/PM selector set.</summary>
    public TimeModel WithPeriod(bool pm) => this with { Hour = Hour % 12 + (pm ? 12 : 0) };

    private static int Wrap(int value, int count) => (value % count + count) % count;

}

internal enum TimeInputError
{
    None,
    Hour,
    Hour24,
    Minute,
}

/// <param name="Accepted">False when the edit isn't at most two digits; the field reverts it.</param>
/// <param name="Time">The new time, or the old one when the edit is rejected or out of range.</param>
/// <param name="Error">What the field shows as its error.</param>
/// <param name="AdvanceToMinute">Move focus to the minute field.</param>
internal readonly record struct TimeEntry(bool Accepted, TimeModel Time, TimeInputError Error, bool AdvanceToMinute);
