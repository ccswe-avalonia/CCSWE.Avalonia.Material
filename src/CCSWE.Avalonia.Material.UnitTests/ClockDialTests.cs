using System.Diagnostics.CodeAnalysis;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Threading;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class ClockDialTests
{
    // The point on the dial at a clock angle in degrees and a radius as a fraction of the dial's size.
    private static Point At(ClockDial dial, Window window, double degrees, double radiusRatio)
    {
        var radians = degrees * Math.PI / 180;
        var size = dial.Bounds.Width;
        var local = new Point(size / 2 + Math.Sin(radians) * size * radiusRatio, size / 2 - Math.Cos(radians) * size * radiusRatio);
        return dial.TranslatePoint(local, window)!.Value;
    }

    private static void Press(Window window, Key key)
    {
        window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
        window.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, null);
        Dispatcher.UIThread.RunJobs();
    }

    private static (Window Window, ClockDial Dial) Show(TimeModel time, bool minutes = false)
    {
        var dial = new ClockDial { Time = time, IsMinuteDial = minutes };
        var window = new Window { Width = 400, Height = 400, Content = dial };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, dial);
    }

    private static void Tap(Window window, Point point)
    {
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    public class When_Pointing : ClockDialTests
    {
        [AvaloniaTest]
        public void It_picks_the_hour_and_raises_HourPicked_on_release()
        {
            var (window, dial) = Show(new TimeModel(14, 0, false));
            var picked = 0;
            dial.HourPicked += (_, _) => picked++;

            Tap(window, At(dial, window, 90, 101.0 / 256));

            Assert.That((dial.Time.Hour, picked), Is.EqualTo((15, 1)));
        }

        [TestCase(69.0 / 256, 15)]
        [TestCase(101.0 / 256, 3)]
        [AvaloniaTest]
        public void It_picks_the_ring_on_the_24_hour_dial(double radiusRatio, int expected)
        {
            var (window, dial) = Show(new TimeModel(0, 0, true));

            Tap(window, At(dial, window, 90, radiusRatio));

            Assert.That(dial.Time.Hour, Is.EqualTo(expected));
        }

        [AvaloniaTest]
        public void It_snaps_a_minute_tap_to_5()
        {
            var (window, dial) = Show(new TimeModel(9, 0, false), minutes: true);

            Tap(window, At(dial, window, 13 * 6, 101.0 / 256));

            Assert.That(dial.Time.Minute, Is.EqualTo(15));
        }

        [AvaloniaTest]
        public void It_snaps_a_minute_drag_to_1()
        {
            var (window, dial) = Show(new TimeModel(9, 0, false), minutes: true);
            var picked = 0;
            dial.HourPicked += (_, _) => picked++;

            window.MouseDown(At(dial, window, 0, 101.0 / 256), MouseButton.Left);
            window.MouseMove(At(dial, window, 13 * 6, 101.0 / 256));
            window.MouseUp(At(dial, window, 13 * 6, 101.0 / 256), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.That((dial.Time.Minute, picked), Is.EqualTo((13, 0)));
        }
    }

    public class When_Using_The_Keyboard : ClockDialTests
    {
        [AvaloniaTest]
        public void It_steps_the_hour_and_keeps_the_period()
        {
            var (window, dial) = Show(new TimeModel(11, 0, false));
            dial.Focus();

            Press(window, Key.Up);

            Assert.That(dial.Time.Hour, Is.EqualTo(0));
        }

        [AvaloniaTest]
        public void It_steps_minutes_by_5_with_PageUp()
        {
            var (window, dial) = Show(new TimeModel(9, 58, false), minutes: true);
            dial.Focus();

            Press(window, Key.PageUp);

            Assert.That(dial.Time.Minute, Is.EqualTo(3));
        }

        [AvaloniaTest]
        public void It_raises_HourPicked_on_Enter()
        {
            var (window, dial) = Show(new TimeModel(9, 0, false));
            var picked = 0;
            dial.HourPicked += (_, _) => picked++;
            dial.Focus();

            Press(window, Key.Enter);

            Assert.That(picked, Is.EqualTo(1));
        }
    }

    public class When_Read_By_Assistive_Technology : ClockDialTests
    {
        [AvaloniaTest]
        public void It_is_a_named_range_of_hours()
        {
            var (_, dial) = Show(new TimeModel(19, 0, false));
            var peer = ControlAutomationPeer.CreatePeerForElement(dial);
            var range = (IRangeValueProvider)peer;

            Assert.That((peer.GetName(), range.Value, range.Minimum, range.Maximum), Is.EqualTo(("Select hour", 7d, 1d, 12d)));
        }

        [AvaloniaTest]
        public void It_is_a_named_range_of_minutes()
        {
            var (_, dial) = Show(new TimeModel(19, 40, false), minutes: true);
            var peer = ControlAutomationPeer.CreatePeerForElement(dial);
            var range = (IRangeValueProvider)peer;

            Assert.That((peer.GetName(), range.Value, range.Minimum, range.Maximum), Is.EqualTo(("Select minutes", 40d, 0d, 59d)));
        }

        [AvaloniaTest]
        public void It_sets_the_hour_and_keeps_the_period()
        {
            var (_, dial) = Show(new TimeModel(19, 0, false));
            var range = (IRangeValueProvider)ControlAutomationPeer.CreatePeerForElement(dial);

            range.SetValue(12);

            Assert.That(dial.Time.Hour, Is.EqualTo(12));
        }
    }
}
