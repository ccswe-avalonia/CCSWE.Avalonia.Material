using System.Diagnostics.CodeAnalysis;
using CCSWE.Avalonia.Material;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class RangeSelectionTests
{
    private static readonly DateOnly Day10 = new(2026, 12, 10);
    private static readonly DateOnly Day15 = new(2026, 12, 15);
    private static readonly DateOnly Day20 = new(2026, 12, 20);

    public class When_Selecting : RangeSelectionTests
    {
        [Test]
        public void It_sets_the_start_when_nothing_is_selected() =>
            Assert.That(new RangeSelection(null, null).Select(Day15), Is.EqualTo(new RangeSelection(Day15, null)));

        [TestCase(15)]
        [TestCase(20)]
        public void It_sets_the_end_on_or_after_the_start(int day)
        {
            var date = new DateOnly(2026, 12, day);

            Assert.That(new RangeSelection(Day15, null).Select(date), Is.EqualTo(new RangeSelection(Day15, date)));
        }

        [Test]
        public void It_moves_the_start_before_the_start() =>
            Assert.That(new RangeSelection(Day15, null).Select(Day10), Is.EqualTo(new RangeSelection(Day10, null)));

        [Test]
        public void It_starts_again_after_a_complete_range() =>
            Assert.That(new RangeSelection(Day10, Day15).Select(Day20), Is.EqualTo(new RangeSelection(Day20, null)));
    }

    public class When_Checking : RangeSelectionTests
    {
        [TestCase(10, false)]
        [TestCase(15, true)]
        [TestCase(20, false)]
        public void It_marks_the_days_between_the_ends(int day, bool expected) =>
            Assert.That(new RangeSelection(Day10, Day20).IsBetween(new DateOnly(2026, 12, day)), Is.EqualTo(expected));

        [Test]
        public void It_marks_nothing_in_range_without_an_end() =>
            Assert.That(new RangeSelection(Day10, null).IsBetween(Day15), Is.False);

        [TestCase(10, 20, true)]
        [TestCase(20, 20, true)]
        [TestCase(20, 10, false)]
        public void It_requires_the_end_on_or_after_the_start(int start, int end, bool expected) =>
            Assert.That(new RangeSelection(new DateOnly(2026, 12, start), new DateOnly(2026, 12, end)).IsValid, Is.EqualTo(expected));
    }
}
