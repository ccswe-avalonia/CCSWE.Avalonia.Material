using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using CCSWE.Avalonia.Material;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class NarrowDayNameConverterTests
{
    private static object Convert(object? value, string cultureName)
    {
        var current = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);

        try
        {
            return NarrowDayNameConverter.Instance.Convert(value, typeof(string), null, CultureInfo.CurrentCulture);
        }
        finally
        {
            CultureInfo.CurrentCulture = current;
        }
    }

    public class When_Converting : NarrowDayNameConverterTests
    {
        [TestCase("Su", "S")]
        [TestCase("S", "S")]
        [TestCase("e\u0301te", "e\u0301")]
        [TestCase("👍🏽x", "👍🏽")]
        public void It_returns_the_first_text_element(string value, string expected) =>
            Assert.That(Convert(value, "en-US"), Is.EqualTo(expected));

        [Test]
        public void It_keeps_names_whole_when_shortening_would_repeat_a_label() =>
            Assert.That(Convert("T2", "vi-VN"), Is.EqualTo("T2"));

        [Test]
        public void It_returns_empty_for_an_empty_string() =>
            Assert.That(Convert(string.Empty, "en-US"), Is.EqualTo(string.Empty));

        [Test]
        public void It_returns_empty_for_null() =>
            Assert.That(Convert(null, "en-US"), Is.EqualTo(string.Empty));

        [Test]
        public void It_returns_empty_for_a_non_string() =>
            Assert.That(Convert(42, "en-US"), Is.EqualTo(string.Empty));
    }

    public class When_Shortening_A_Week : NarrowDayNameConverterTests
    {
        [Test]
        public void It_shortens_each_name() =>
            Assert.That(NarrowDayNameConverter.Shorten(["Mo", "Di", "Mi", "Do", "Fr", "Sa", "So"]),
                Is.EqualTo(new[] { "M", "D", "M", "D", "F", "S", "S" }));

        [Test]
        public void It_keeps_names_whole_when_shortening_would_repeat_a_label() =>
            Assert.That(NarrowDayNameConverter.Shorten(["CN", "T2", "T3", "T4", "T5", "T6", "T7"]),
                Is.EqualTo(new[] { "CN", "T2", "T3", "T4", "T5", "T6", "T7" }));
    }
}
