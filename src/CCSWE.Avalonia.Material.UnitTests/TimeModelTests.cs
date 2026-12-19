using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using CCSWE.Avalonia.Material;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class TimeModelTests
{
    // Points on a dial of radius 100, centered at the origin, y down.
    private static (double X, double Y) At(double degrees, double radius = 100)
    {
        var radians = degrees * Math.PI / 180;
        return (Math.Sin(radians) * radius, -Math.Cos(radians) * radius);
    }

    public class When_Displaying : TimeModelTests
    {
        [TestCase(0, 12, false)]
        [TestCase(11, 11, false)]
        [TestCase(12, 12, true)]
        [TestCase(13, 1, true)]
        public void It_shows_12_hour_time_with_a_period(int hour, int display, bool pm)
        {
            var time = new TimeModel(hour, 0, false);

            Assert.That((time.DisplayHour, time.IsPm), Is.EqualTo((display, pm)));
        }

        [TestCase(0)]
        [TestCase(13)]
        public void It_shows_24_hour_time_as_is(int hour) =>
            Assert.That(new TimeModel(hour, 0, true).DisplayHour, Is.EqualTo(hour));

        [TestCase("en-US", false)]
        [TestCase("de-DE", true)]
        [TestCase("ja-JP", true)]
        [TestCase("ko-KR", false)]
        public void It_reads_the_clock_from_the_culture(string culture, bool expected) =>
            Assert.That(TimeModel.Uses24Hour(CultureInfo.GetCultureInfo(culture)), Is.EqualTo(expected));

        [TestCase(1, false)]
        [TestCase(13, true)]
        public void It_switches_the_period_keeping_the_hour(int hour, bool pm) =>
            Assert.That(new TimeModel(hour, 30, false).WithPeriod(!pm), Is.EqualTo(new TimeModel(pm ? hour - 12 : hour + 12, 30, false)));
    }

    public class When_Using_The_Dial : TimeModelTests
    {
        [TestCase(0, 0)]
        [TestCase(90, 3)]
        [TestCase(104, 3)]
        [TestCase(106, 4)]
        [TestCase(359, 0)]
        public void It_picks_the_nearest_hour_keeping_the_period(double degrees, int index)
        {
            var (x, y) = At(degrees);

            Assert.Multiple(() =>
            {
                Assert.That(new TimeModel(9, 0, false).WithHourAt(x, y, 70).Hour, Is.EqualTo(index));
                Assert.That(new TimeModel(21, 0, false).WithHourAt(x, y, 70).Hour, Is.EqualTo(index + 12));
            });
        }

        [TestCase(0, 100, 0)]
        [TestCase(0, 60, 12)]
        [TestCase(90, 100, 3)]
        [TestCase(90, 60, 15)]
        public void It_picks_the_ring_on_the_24_hour_dial(double degrees, double radius, int expected)
        {
            var (x, y) = At(degrees, radius);

            Assert.That(new TimeModel(9, 0, true).WithHourAt(x, y, 70).Hour, Is.EqualTo(expected));
        }

        [TestCase(14, true, 15)]
        [TestCase(14, false, 14)]
        [TestCase(58, true, 0)]
        [TestCase(59.6, false, 0)]
        [TestCase(58.6, false, 59)]
        public void It_snaps_minutes_to_5_on_tap_and_1_on_drag(double minutes, bool tap, int expected)
        {
            var (x, y) = At(minutes * 6);

            Assert.That(new TimeModel(9, 0, false).WithMinuteAt(x, y, tap).Minute, Is.EqualTo(expected));
        }

        [Test]
        public void It_reports_the_selector_angles_clockwise_from_12()
        {
            var time = new TimeModel(15, 45, true);

            Assert.Multiple(() =>
            {
                Assert.That(time.HourAngle, Is.EqualTo(Math.PI / 2).Within(1e-9));
                Assert.That(time.MinuteAngle, Is.EqualTo(Math.PI * 1.5).Within(1e-9));
                Assert.That(time.IsHourOnInnerRing, Is.True);
            });
        }
    }

    public class When_Typing_An_Hour : TimeModelTests
    {
        [TestCase("1", false, 13, false)]
        [TestCase("12", false, 12, true)]
        [TestCase("12", true, 0, true)]
        [TestCase("09", true, 9, true)]
        public void It_keeps_the_period_in_12_hour_mode(string text, bool am, int hour, bool advance)
        {
            var entry = new TimeModel(am ? 1 : 13, 0, false).EnterHour(text, typedDigit: true);

            Assert.That(entry, Is.EqualTo(new TimeEntry(true, new TimeModel(hour, 0, false), TimeInputError.None, advance)));
        }

        [TestCase("1", true, false)]
        [TestCase("2", true, true)]
        [TestCase("2", false, false)]
        public void It_advances_after_a_digit_no_hour_can_follow(string text, bool typedDigit, bool advance) =>
            Assert.That(new TimeModel(1, 0, false).EnterHour(text, typedDigit).AdvanceToMinute, Is.EqualTo(advance));

        [Test]
        public void It_does_not_advance_on_one_digit_in_24_hour_mode() =>
            Assert.That(new TimeModel(1, 0, true).EnterHour("5", typedDigit: true).AdvanceToMinute, Is.False);

        [TestCase("00", false)]
        [TestCase("13", false)]
        [TestCase("24", true)]
        public void It_reports_an_hour_out_of_range_keeping_the_time(string text, bool is24Hour)
        {
            var time = new TimeModel(1, 0, is24Hour);
            var error = is24Hour ? TimeInputError.Hour24 : TimeInputError.Hour;

            Assert.That(time.EnterHour(text, typedDigit: true), Is.EqualTo(new TimeEntry(true, time, error, false)));
        }

        [Test]
        public void It_waits_for_a_second_digit_after_a_lone_0_in_12_hour_mode()
        {
            var time = new TimeModel(1, 0, false);

            Assert.That(time.EnterHour("0", typedDigit: true), Is.EqualTo(new TimeEntry(true, time, TimeInputError.None, false)));
        }

        [TestCase("123")]
        [TestCase("1a")]
        [TestCase("-1")]
        public void It_rejects_text_that_is_not_two_digits(string text) =>
            Assert.That(new TimeModel(1, 0, true).EnterHour(text, typedDigit: true).Accepted, Is.False);

        [TestCase(false, 13, 12)]
        [TestCase(false, 1, 0)]
        [TestCase(true, 13, 0)]
        public void It_clears_to_the_top_of_the_dial(bool is24Hour, int hour, int expected) =>
            Assert.That(new TimeModel(hour, 0, is24Hour).EnterHour("", typedDigit: false).Time.Hour, Is.EqualTo(expected));
    }

    public class When_Typing_A_Minute : TimeModelTests
    {
        [TestCase("5", 5)]
        [TestCase("59", 59)]
        [TestCase("", 0)]
        public void It_sets_the_minute(string text, int expected) =>
            Assert.That(new TimeModel(1, 30, false).EnterMinute(text).Time.Minute, Is.EqualTo(expected));

        [Test]
        public void It_reports_a_minute_out_of_range_keeping_the_time()
        {
            var time = new TimeModel(1, 30, false);

            Assert.That(time.EnterMinute("60"), Is.EqualTo(new TimeEntry(true, time, TimeInputError.Minute, false)));
        }

        [Test]
        public void It_rejects_text_that_is_not_two_digits() =>
            Assert.That(new TimeModel(1, 30, false).EnterMinute("100").Accepted, Is.False);
    }

    public class When_Formatting : TimeModelTests
    {
        // Null expects the culture's short time, whose spacing differs between ICU versions.
        [TestCase("en-US", null, null)]
        [TestCase("en-US", true, "14:05")]
        [TestCase("de-DE", null, null)]
        [TestCase("de-DE", true, "14:05")]
        [TestCase("de-DE", false, "2:05 PM")]
        public void It_uses_the_culture_unless_overridden(string culture, bool? is24Hour, string? expected)
        {
            var info = CultureInfo.GetCultureInfo(culture);
            var time = new TimeOnly(14, 5);

            Assert.That(TimeModel.Format(time, is24Hour, info), Is.EqualTo(expected ?? time.ToString("t", info)));
        }

        [Test]
        public void It_uses_12_hour_time_for_en_US() =>
            Assert.That(TimeModel.Format(new TimeOnly(14, 5), null, CultureInfo.GetCultureInfo("en-US")), Does.StartWith("2:05").And.EndWith("PM"));
    }

    public class When_Stepping : TimeModelTests
    {
        [TestCase(23, 1, 0)]
        [TestCase(0, -1, 23)]
        public void It_wraps_24_hour_time(int hour, int delta, int expected) =>
            Assert.That(new TimeModel(hour, 0, true).StepHour(delta).Hour, Is.EqualTo(expected));

        [TestCase(11, 1, 0)]
        [TestCase(12, -1, 23)]
        [TestCase(23, 1, 12)]
        [TestCase(0, -1, 11)]
        public void It_keeps_the_period_of_12_hour_time(int hour, int delta, int expected) =>
            Assert.That(new TimeModel(hour, 0, false).StepHour(delta).Hour, Is.EqualTo(expected));

        [TestCase(59, 1, 0)]
        [TestCase(2, -5, 57)]
        public void It_wraps_minutes(int minute, int delta, int expected) =>
            Assert.That(new TimeModel(9, minute, false).StepMinute(delta).Minute, Is.EqualTo(expected));
    }
}
