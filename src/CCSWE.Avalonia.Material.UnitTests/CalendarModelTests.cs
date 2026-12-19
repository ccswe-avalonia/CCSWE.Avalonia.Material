using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using CCSWE.Avalonia.Material;
using Moq;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class CalendarModelTests
{
    private static CalendarModel Model(string culture = "en-US") => new(CultureInfo.GetCultureInfo(culture));

    public class When_Formatting : CalendarModelTests
    {
        [TestCase("en-US", "Dec 18, 2026")]
        [TestCase("de-DE", "18. Dez. 2026")]
        [TestCase("ja-JP", "2026年12月18日")]
        [TestCase("fa-IR", "2026 دسامبر 18")]
        [TestCase("hu-HU", "2026. dec. 18.")]
        [TestCase("th-TH", "18 ธ.ค. 2026")]
        [TestCase("shn-TH", "2026 တီႇ 18")]
        public void It_formats_the_headline_without_the_weekday(string culture, string expected) =>
            Assert.That(Model(culture).FormatHeadline(new DateOnly(2026, 12, 18)), Is.EqualTo(expected));

        [TestCase("en-US", "December 2026")]
        [TestCase("ja-JP", "2026年12月")]
        [TestCase("th-TH", "ธันวาคม 2026")]
        [TestCase("lrc-IR", "2026 دئسامر")]
        public void It_formats_the_month_title_in_gregorian_years(string culture, string expected) =>
            Assert.That(Model(culture).FormatMonthTitle(new DateOnly(2026, 12, 18)), Is.EqualTo(expected));

        [TestCase("en-US", "MM/dd/yyyy", '/', "MM/DD/YYYY")]
        [TestCase("de-DE", "dd.MM.yyyy", '.', "DD.MM.YYYY")]
        [TestCase("ja-JP", "yyyy/MM/dd", '/', "YYYY/MM/DD")]
        [TestCase("hu-HU", "yyyy.MM.dd", '.', "YYYY.MM.DD")]
        [TestCase("ar-SA", "dd/MM/yyyy", '/', "DD/MM/YYYY")]
        public void It_derives_the_input_format_from_the_short_date(string culture, string pattern, char delimiter, string placeholder)
        {
            var format = Model(culture).InputFormat;

            Assert.Multiple(() =>
            {
                Assert.That(format.Pattern, Is.EqualTo(pattern));
                Assert.That(format.Delimiter, Is.EqualTo(delimiter));
                Assert.That(format.Placeholder, Is.EqualTo(placeholder));
            });
        }

        [TestCase("yyyy MM dd")]
        [TestCase("d MMMM yyyy")]
        [TestCase("d/M/yy/yy")]
        public void It_falls_back_when_the_short_date_does_not_make_an_input_format(string pattern) =>
            Assert.That(DateInputFormat.FromPattern(pattern).Pattern, Is.EqualTo("MM/dd/yyyy"));

        [TestCase("", "")]
        [TestCase("1", "1")]
        [TestCase("12", "12/")]
        [TestCase("121", "12/1")]
        [TestCase("1218", "12/18/")]
        [TestCase("12182026", "12/18/2026")]
        public void It_inserts_the_delimiters_as_digits_are_typed(string digits, string expected) =>
            Assert.That(Model().InputFormat.FormatInput(digits), Is.EqualTo(expected));

        [Test]
        public void It_writes_a_date_as_digits_in_the_culture_order() =>
            Assert.That(Model("de-DE").InputFormat.FormatDigits(new DateOnly(2026, 3, 9)), Is.EqualTo("09032026"));

        [TestCase("en-US", "Su", "Sa")]
        [TestCase("de-DE", "Mo.", "So.")]
        public void It_starts_the_weekday_names_on_the_first_day_of_the_week(string culture, string first, string last)
        {
            var names = Model(culture).WeekdayNames;

            Assert.That(new[] { names[0], names[6] }, Is.EqualTo(new[] { first, last }));
        }
    }

    public class When_Laying_Out_A_Month : CalendarModelTests
    {
        [TestCase("en-US", 2)]
        [TestCase("de-DE", 1)]
        public void It_counts_the_blanks_before_the_first(string culture, int expected) =>
            Assert.That(Model(culture).GetMonth(2026, 12).LeadingBlanks, Is.EqualTo(expected));

        [TestCase(2028, 29)]
        [TestCase(2026, 28)]
        public void It_counts_the_days_of_february(int year, int expected) =>
            Assert.That(Model().GetMonth(year, 2).DayCount, Is.EqualTo(expected));

        [Test]
        public void It_maps_cells_to_dates_and_blanks()
        {
            var month = Model().GetMonth(2026, 12);

            Assert.Multiple(() =>
            {
                Assert.That(month.DateAt(1), Is.Null);
                Assert.That(month.DateAt(2), Is.EqualTo(new DateOnly(2026, 12, 1)));
                Assert.That(month.DateAt(32), Is.EqualTo(new DateOnly(2026, 12, 31)));
                Assert.That(month.DateAt(33), Is.Null);
            });
        }

        [Test]
        public void It_fits_the_longest_month_in_six_rows()
        {
            // August 2026 starts on a Saturday: 6 blanks + 31 days, the most a month needs.
            var month = Model().GetMonth(2026, 8);

            Assert.That(month.DateAt(CalendarMonth.CellCount - 1), Is.Null);
            Assert.That(month.LeadingBlanks + month.DayCount, Is.EqualTo(37));
        }
    }

    public class When_Getting_Today : CalendarModelTests
    {
        [Test]
        public void It_uses_the_local_date_of_the_time_provider()
        {
            var time = new Mock<TimeProvider> { CallBase = true };
            time.Setup(t => t.GetUtcNow()).Returns(new DateTimeOffset(2026, 12, 19, 3, 0, 0, TimeSpan.Zero));
            time.Setup(t => t.LocalTimeZone).Returns(TimeZoneInfo.CreateCustomTimeZone("UTC-7", TimeSpan.FromHours(-7), "UTC-7", "UTC-7"));

            Assert.That(new CalendarModel(CultureInfo.InvariantCulture, time.Object).Today, Is.EqualTo(new DateOnly(2026, 12, 18)));
        }
    }

    public class When_Selecting : CalendarModelTests
    {
        [Test]
        public void It_limits_dates_to_min_and_max()
        {
            var model = Model();
            model.MinDate = new DateOnly(2026, 12, 10);
            model.MaxDate = new DateOnly(2026, 12, 20);

            Assert.Multiple(() =>
            {
                Assert.That(model.IsSelectable(new DateOnly(2026, 12, 9)), Is.False);
                Assert.That(model.IsSelectable(new DateOnly(2026, 12, 10)), Is.True);
                Assert.That(model.IsSelectable(new DateOnly(2026, 12, 20)), Is.True);
                Assert.That(model.IsSelectable(new DateOnly(2026, 12, 21)), Is.False);
            });
        }

        [Test]
        public void It_applies_the_date_and_year_filters()
        {
            var model = Model();
            model.DateFilter = d => d.DayOfWeek != DayOfWeek.Sunday;
            model.YearFilter = y => y != 2027;

            Assert.Multiple(() =>
            {
                Assert.That(model.IsSelectable(new DateOnly(2026, 12, 20)), Is.False);
                Assert.That(model.IsSelectable(new DateOnly(2026, 12, 21)), Is.True);
                Assert.That(model.IsSelectable(new DateOnly(2027, 1, 4)), Is.False);
                Assert.That(model.IsYearSelectable(2027), Is.False);
            });
        }

        [TestCase(1899, false)]
        [TestCase(1900, true)]
        [TestCase(2100, true)]
        [TestCase(2101, false)]
        public void It_limits_years_to_the_year_range(int year, bool expected) =>
            Assert.That(Model().IsYearSelectable(year), Is.EqualTo(expected));

        [Test]
        public void It_limits_years_to_min_and_max_dates()
        {
            var model = Model();
            model.MinDate = new DateOnly(2020, 6, 1);
            model.MaxDate = new DateOnly(2030, 6, 1);

            Assert.That(new[] { 2019, 2020, 2030, 2031 }.Select(model.IsYearSelectable), Is.EqualTo(new[] { false, true, true, false }));
        }
    }

    public class When_Validating_Input : CalendarModelTests
    {
        [TestCase("")]
        [TestCase("12/18/202")]
        public void It_returns_nothing_for_incomplete_input(string text) =>
            Assert.That(Model().Validate(text), Is.EqualTo(new DateInputResult(null, DateInputError.None)));

        [Test]
        public void It_reports_more_digits_than_the_pattern() =>
            Assert.That(Model().Validate("121820269"), Is.EqualTo(new DateInputResult(null, DateInputError.Pattern)));

        [Test]
        public void It_parses_a_valid_date() =>
            Assert.That(Model("de-DE").Validate("18.12.2026"), Is.EqualTo(new DateInputResult(new DateOnly(2026, 12, 18), DateInputError.None)));

        [Test]
        public void It_reports_a_date_that_does_not_parse_before_the_year_range() =>
            Assert.That(Model().Validate("13/18/3000").Error, Is.EqualTo(DateInputError.Pattern));

        [Test]
        public void It_reports_the_year_range_before_a_date_that_is_not_allowed()
        {
            var model = Model();
            model.DateFilter = _ => false;

            Assert.That(model.Validate("12/18/2101").Error, Is.EqualTo(DateInputError.YearRange));
        }

        [Test]
        public void It_reports_a_date_that_is_not_allowed()
        {
            var model = Model();
            model.MaxDate = new DateOnly(2026, 12, 17);

            Assert.That(model.Validate("12/18/2026"), Is.EqualTo(new DateInputResult(new DateOnly(2026, 12, 18), DateInputError.NotAllowed)));
        }

        [Test]
        public void It_reports_a_date_before_notBefore_as_an_invalid_range()
        {
            var notBefore = new DateOnly(2026, 12, 18);

            Assert.Multiple(() =>
            {
                Assert.That(Model().Validate("12/17/2026", notBefore), Is.EqualTo(new DateInputResult(new DateOnly(2026, 12, 17), DateInputError.InvalidRange)));
                Assert.That(Model().Validate("12/18/2026", notBefore), Is.EqualTo(new DateInputResult(new DateOnly(2026, 12, 18), DateInputError.None)));
            });
        }

        [Test]
        public void It_reports_a_date_that_is_not_allowed_before_an_invalid_range()
        {
            var model = Model();
            model.MaxDate = new DateOnly(2026, 12, 10);

            Assert.That(model.Validate("12/17/2026", new DateOnly(2026, 12, 18)).Error, Is.EqualTo(DateInputError.NotAllowed));
        }
    }
}
