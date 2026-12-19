using System.Globalization;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// The date rules shared by the date pickers, ported from Compose Material 3: the month grid, selectable dates,
/// formats and typed-input validation. Dates are Gregorian whatever the culture's default calendar; names and
/// patterns come from the culture.
/// </summary>
internal sealed class CalendarModel
{
    public const int DefaultMaxYear = 2100;
    public const int DefaultMinYear = 1900;

    private readonly TimeProvider _timeProvider;

    public CalendarModel(CultureInfo? culture = null, TimeProvider? timeProvider = null)
    {
        Format = GregorianFormat(culture ?? CultureInfo.CurrentCulture);
        InputFormat = DateInputFormat.FromPattern(Format.ShortDatePattern);
        HeadlinePattern = DatePattern(Format.LongDatePattern, abbreviateMonth: true);
        MonthTitlePattern = DatePattern(Format.YearMonthPattern, abbreviateMonth: false);
        _timeProvider = timeProvider ?? TimeProvider.System;

        var weekdayNames = new string[7];
        for (var i = 0; i < weekdayNames.Length; i++)
        {
            weekdayNames[i] = Format.ShortestDayNames[((int)Format.FirstDayOfWeek + i) % 7];
        }

        WeekdayNames = weekdayNames;
    }

    /// <summary>Extra rule a date must pass to be selectable.</summary>
    public Func<DateOnly, bool>? DateFilter { get; set; }

    public DayOfWeek FirstDayOfWeek => Format.FirstDayOfWeek;

    /// <summary>The culture's formats on the Gregorian calendar.</summary>
    public DateTimeFormatInfo Format { get; }

    /// <summary>The culture's long date without the weekday and with abbreviated months (yMMMd).</summary>
    public string HeadlinePattern { get; }

    public DateInputFormat InputFormat { get; }

    public DateOnly? MaxDate { get; set; }

    public int MaxYear { get; set; } = DefaultMaxYear;

    public DateOnly? MinDate { get; set; }

    /// <summary>The culture's year and month without the era (yMMMM).</summary>
    public string MonthTitlePattern { get; }

    public int MinYear { get; set; } = DefaultMinYear;

    public DateOnly Today => DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

    /// <summary>The culture's shortest day names, starting at <see cref="FirstDayOfWeek"/>.</summary>
    public IReadOnlyList<string> WeekdayNames { get; }

    /// <summary>Extra rule a year must pass to be selectable.</summary>
    public Func<int, bool>? YearFilter { get; set; }

    public string FormatHeadline(DateOnly date) => date.ToString(HeadlinePattern, Format);

    public string FormatMonthTitle(DateOnly date) => date.ToString(MonthTitlePattern, Format);

    public CalendarMonth GetMonth(int year, int month)
    {
        var start = new DateOnly(year, month, 1);
        var leadingBlanks = ((int)start.DayOfWeek - (int)FirstDayOfWeek + 7) % 7;
        return new CalendarMonth(start, DateTime.DaysInMonth(year, month), leadingBlanks);
    }

    public bool IsSelectable(DateOnly date) =>
        IsYearSelectable(date.Year)
        && (MinDate is not { } min || date >= min)
        && (MaxDate is not { } max || date <= max)
        && (DateFilter?.Invoke(date) ?? true);

    public bool IsYearSelectable(int year) =>
        year >= MinYear && year <= MaxYear
        && (MinDate is not { } min || year >= min.Year)
        && (MaxDate is not { } max || year <= max.Year)
        && (YearFilter?.Invoke(year) ?? true);

    /// <summary>
    /// Validates typed input, checking the pattern, then the year range, then whether the date is selectable, then
    /// that it isn't before <paramref name="notBefore"/> (a range's start), as Compose's <c>DateInputValidator</c>
    /// does. Input with fewer digits than the pattern is incomplete: no date and no error.
    /// </summary>
    public DateInputResult Validate(ReadOnlySpan<char> text, DateOnly? notBefore = null)
    {
        Span<char> digits = stackalloc char[DateInputFormat.DigitCount];
        var count = DateInputFormat.ExtractDigits(text, digits);
        if (count < DateInputFormat.DigitCount)
        {
            return new DateInputResult(null, DateInputError.None);
        }

        if (count > DateInputFormat.DigitCount)
        {
            return new DateInputResult(null, DateInputError.Pattern);
        }

        if (!DateOnly.TryParseExact(digits, InputFormat.DigitPattern, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return new DateInputResult(null, DateInputError.Pattern);
        }

        if (date.Year < MinYear || date.Year > MaxYear)
        {
            return new DateInputResult(date, DateInputError.YearRange);
        }

        if (!IsSelectable(date))
        {
            return new DateInputResult(date, DateInputError.NotAllowed);
        }

        return date < notBefore
            ? new DateInputResult(date, DateInputError.InvalidRange)
            : new DateInputResult(date, DateInputError.None);
    }

    // .NET has no date skeletons, so yMMMd comes from the long date and yMMMM from the year-month pattern: drop the
    // weekday and the era with the separators that tie them to the date, and for yMMMd shorten MMMM to MMM.
    internal static string DatePattern(string pattern, bool abbreviateMonth)
    {
        var tokens = PatternToken.Split(pattern);

        for (var i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            if (!token.IsField || !(token.Text[0] == 'g' || (token.Text[0] == 'd' && token.Text.Length >= 3)))
            {
                continue;
            }

            tokens.RemoveAt(i);
            var hasFieldAfter = tokens.Skip(i).Any(t => t.IsField);
            if (hasFieldAfter)
            {
                // Leading or inner: the literals up to the next field belong to it ("dddd, ", "dddd'ที่ '", "g ").
                while (i < tokens.Count && !tokens[i].IsField)
                {
                    tokens.RemoveAt(i);
                }
            }
            else
            {
                // Trailing: only whitespace and commas before it ("d, dddd"); a literal such as 日 or the
                // ordinal dot in "d., dddd" belongs to the day.
                while (i > 0 && !tokens[i - 1].IsField)
                {
                    var trimmed = tokens[i - 1].Text.TrimEnd(TrailingSeparators);
                    if (trimmed.Length == tokens[i - 1].Text.Length)
                    {
                        break;
                    }

                    if (trimmed.Length > 0)
                    {
                        tokens[i - 1] = tokens[i - 1] with { Text = trimmed };
                        break;
                    }

                    tokens.RemoveAt(--i);
                }
            }

            i--;
        }

        return string.Concat(tokens.Select(t => abbreviateMonth && t.IsField && t.Text == "MMMM" ? "MMM" : t.Text)).Trim();
    }

    private static DateTimeFormatInfo GregorianFormat(CultureInfo culture)
    {
        var format = culture.DateTimeFormat;
        if (format.Calendar is GregorianCalendar)
        {
            return format;
        }

        var gregorian = culture.OptionalCalendars
            .OfType<GregorianCalendar>()
            .OrderBy(c => c.CalendarType != GregorianCalendarTypes.Localized)
            .FirstOrDefault();

        if (gregorian is null)
        {
            return CultureInfo.InvariantCulture.DateTimeFormat;
        }

        format = (DateTimeFormatInfo)format.Clone();
        format.Calendar = gregorian;
        return DateTimeFormatInfo.ReadOnly(format);
    }

    private static readonly char[] TrailingSeparators = [' ', '\u00A0', ',', '،', '，', '、', '-'];

    private readonly record struct PatternToken(string Text, bool IsField)
    {
        private const string FieldLetters = "dfFghHKmMstyz";

        public static List<PatternToken> Split(string pattern)
        {
            var tokens = new List<PatternToken>();
            var span = pattern.AsSpan();
            var literalStart = 0;
            var i = 0;

            while (i < span.Length)
            {
                var c = span[i];
                if (FieldLetters.Contains(c))
                {
                    AddLiteral(tokens, span[literalStart..i]);
                    var end = i + 1;
                    while (end < span.Length && span[end] == c)
                    {
                        end++;
                    }

                    tokens.Add(new PatternToken(span[i..end].ToString(), true));
                    literalStart = i = end;
                }
                else if (c is '\'' or '"')
                {
                    var close = span[(i + 1)..].IndexOf(c);
                    i = close < 0 ? span.Length : i + close + 2;
                }
                else
                {
                    i += c == '\\' ? 2 : 1;
                }
            }

            AddLiteral(tokens, span[literalStart..Math.Min(i, span.Length)]);
            return tokens;
        }

        private static void AddLiteral(List<PatternToken> tokens, ReadOnlySpan<char> literal)
        {
            if (!literal.IsEmpty)
            {
                tokens.Add(new PatternToken(literal.ToString(), false));
            }
        }
    }
}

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

internal enum DateInputError
{
    None,
    Pattern,
    YearRange,
    NotAllowed,
    InvalidRange,
}

/// <param name="Date">The parsed date, or null when the input is incomplete or doesn't parse.</param>
/// <param name="Error">What the field shows as its error.</param>
internal readonly record struct DateInputResult(DateOnly? Date, DateInputError Error);

/// <summary>
/// The typed-date format from the culture's short date: two-digit day and month, four-digit year, one delimiter
/// (Compose's <c>datePatternAsInputFormat</c>). The field holds digits only and shows the delimiters.
/// </summary>
internal sealed record DateInputFormat(string Pattern, char Delimiter)
{
    public const int DigitCount = 8;

    private static readonly DateInputFormat Fallback = new("MM/dd/yyyy", '/');

    /// <summary>The pattern without delimiters, for parsing the digits.</summary>
    public string DigitPattern { get; } = Pattern.Replace(Delimiter.ToString(), string.Empty);

    /// <summary>The placeholder text, e.g. <c>MM/DD/YYYY</c>.</summary>
    public string Placeholder { get; } = Pattern.ToUpperInvariant();

    /// <summary>
    /// Copies up to <paramref name="digits"/>.Length ASCII digits from <paramref name="text"/> and returns how many
    /// digits the text holds.
    /// </summary>
    public static int ExtractDigits(ReadOnlySpan<char> text, Span<char> digits)
    {
        var count = 0;
        foreach (var c in text)
        {
            if (!char.IsAsciiDigit(c))
            {
                continue;
            }

            if (count < digits.Length)
            {
                digits[count] = c;
            }

            count++;
        }

        return count;
    }

    public static DateInputFormat FromPattern(string shortDatePattern)
    {
        // Keep d, M, y and the delimiters; each field run becomes dd, MM or yyyy.
        Span<char> buffer = stackalloc char[shortDatePattern.Length * 4 + 1];
        var length = 0;
        var span = shortDatePattern.AsSpan();

        for (var i = 0; i < span.Length;)
        {
            var c = span[i];
            var run = 1;
            while (i + run < span.Length && span[i + run] == c)
            {
                run++;
            }

            if (c is 'd' or 'M' or 'y')
            {
                // "My" (Kako) gets a delimiter, as in Compose.
                if (c == 'y' && length > 0 && buffer[length - 1] == 'M')
                {
                    buffer[length++] = '/';
                }

                var width = c == 'y' ? 4 : 2;
                buffer.Slice(length, width).Fill(c);
                length += width;
            }
            else if (c is '/' or '-' or '.')
            {
                buffer.Slice(length, run).Fill(c);
                length += run;
            }

            i += run;
        }

        var pattern = buffer[..length].TrimEnd('.');
        var first = pattern.IndexOfAny('/', '-', '.');
        if (first < 0)
        {
            return Fallback;
        }

        var delimiter = pattern[first];
        var second = pattern.LastIndexOf(delimiter);
        var valid = pattern.Length == 10
                    && second > first
                    && pattern.Count(delimiter) == 2
                    && IsField(pattern[..first]) && IsField(pattern[(first + 1)..second]) && IsField(pattern[(second + 1)..])
                    && pattern.IndexOf("dd") >= 0 && pattern.IndexOf("MM") >= 0;

        return valid ? new DateInputFormat(pattern.ToString(), delimiter) : Fallback;

        static bool IsField(ReadOnlySpan<char> part) => part is "dd" or "MM" or "yyyy";
    }

    /// <summary>The digits of <paramref name="date"/> in this format, for the field's text.</summary>
    public string FormatDigits(DateOnly date) => date.ToString(DigitPattern, CultureInfo.InvariantCulture);

    /// <summary>
    /// Inserts the delimiters into typed digits as Compose's <c>DateOutputTransformation</c> does: each delimiter
    /// appears once the digits before it are complete.
    /// </summary>
    public string FormatInput(ReadOnlySpan<char> digits)
    {
        var first = Pattern.IndexOf(Delimiter);
        var second = Pattern.LastIndexOf(Delimiter);
        Span<char> buffer = stackalloc char[Pattern.Length];
        var length = 0;

        foreach (var digit in digits[..Math.Min(digits.Length, DigitCount)])
        {
            buffer[length++] = digit;
            if (length == first || length == second)
            {
                buffer[length++] = Delimiter;
            }
        }

        return buffer[..length].ToString();
    }
}
