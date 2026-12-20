using System.Diagnostics.CodeAnalysis;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class TimeInputFieldsTests
{
    private static object? Focused(Visual visual) => TopLevel.GetTopLevel(visual)!.FocusManager!.GetFocusedElement();

    private static T Part<T>(Control root, string name) where T : Control =>
        root.GetVisualDescendants().OfType<T>().First(c => c.Name == name);

    private static (Window Window, TimeInputFields Fields) Show(TimeModel time)
    {
        var fields = new TimeInputFields { Time = time };
        var window = new Window { Width = 600, Height = 400, Content = fields };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, fields);
    }

    private static void Type(Window window, string text)
    {
        foreach (var c in text)
        {
            window.KeyTextInput(c.ToString());
            Dispatcher.UIThread.RunJobs();
        }
    }

    public class When_Showing : TimeInputFieldsTests
    {
        [AvaloniaTest]
        public void It_shows_two_digits_and_the_period()
        {
            var (_, fields) = Show(new TimeModel(14, 5, false));

            Assert.That((fields.Hour!.Text, fields.Minute!.Text, Part<PeriodSelector>(fields, TimeInputFields.PeriodPart).IsPm),
                Is.EqualTo(("02", "05", true)));
        }

        [AvaloniaTest]
        public void It_hides_the_period_in_24_hour_mode()
        {
            var (_, fields) = Show(new TimeModel(14, 5, true));

            Assert.That((fields.Hour!.Text, Part<PeriodSelector>(fields, TimeInputFields.PeriodPart).IsVisible), Is.EqualTo(("14", false)));
        }
    }

    public class When_Typing : TimeInputFieldsTests
    {
        [AvaloniaTest]
        public void It_ignores_non_digits()
        {
            var box = new TimeInputBox { Text = "02" };
            var window = new Window { Content = box };
            window.Show();
            box.Focus(NavigationMethod.Tab);

            Type(window, "a");

            Assert.That((box.Text, box.SelectionStart, box.SelectionEnd, box.WasTyped), Is.EqualTo(("02", 0, 2, false)));
        }

        [AvaloniaTest]
        public void It_stays_on_the_hour_when_a_typed_digit_changes_nothing_before_a_delete()
        {
            var (window, fields) = Show(new TimeModel(12, 5, false));
            var hour = fields.Hour!;
            hour.Focus(NavigationMethod.Tab);
            hour.SelectionStart = hour.SelectionEnd = hour.CaretIndex = 0;
            Type(window, "1");

            hour.Text = "2";
            Dispatcher.UIThread.RunJobs();

            Assert.That((fields.Time.Hour, Focused(fields) == hour), Is.EqualTo((14, true)));
        }

        [AvaloniaTest]
        public void It_stays_on_the_hour_after_an_edit_that_wasnt_typed()
        {
            var (window, fields) = Show(new TimeModel(14, 5, false));
            var hour = fields.Hour!;
            hour.Focus(NavigationMethod.Tab);
            Type(window, "1");

            hour.Text = "2";
            Dispatcher.UIThread.RunJobs();

            Assert.That((fields.Time.Hour, Focused(fields) == hour), Is.EqualTo((14, true)));
        }

        [TestCase(0, "12")]
        [TestCase(1, "01")]
        [TestCase(2, "1")]
        [AvaloniaTest]
        public void It_replaces_the_digit_at_the_caret_in_a_full_field(int caret, string expected)
        {
            var (window, fields) = Show(new TimeModel(14, 5, false));
            var hour = fields.Hour!;
            hour.Focus(NavigationMethod.Pointer);
            hour.ClearSelection();
            hour.CaretIndex = caret;

            Type(window, "1");

            Assert.That(hour.Text, Is.EqualTo(expected));
        }

        [AvaloniaTest]
        public void It_takes_a_native_keyboards_digit_as_ascii()
        {
            var (window, fields) = Show(new TimeModel(14, 5, false));
            fields.Hour!.Focus(NavigationMethod.Tab);

            Type(window, "۷");

            Assert.That((fields.Time.Hour, fields.Hour.Text), Is.EqualTo((19, "07")));
        }

        [AvaloniaTest]
        public void It_keeps_the_period_and_moves_to_minutes_after_the_hour()
        {
            var (window, fields) = Show(new TimeModel(14, 5, false));
            fields.Hour!.Focus(NavigationMethod.Tab);

            Type(window, "7");

            Assert.That((fields.Time.Hour, Focused(fields) == fields.Minute), Is.EqualTo((19, true)));
        }

        [AvaloniaTest]
        public void It_shows_the_error_and_keeps_the_last_valid_minute()
        {
            var (window, fields) = Show(new TimeModel(14, 5, false));
            fields.Minute!.Focus(NavigationMethod.Tab);

            Type(window, "75");

            Assert.That((fields.Time.Minute, fields.MinuteSupportingText, fields.Classes.Contains(TimeInputFields.MinuteErrorPseudoClass)),
                Is.EqualTo((7, "Minute must be 0–59", true)));
        }

        [AvaloniaTest]
        public void It_clears_the_error_when_the_time_is_set()
        {
            var (window, fields) = Show(new TimeModel(14, 5, false));
            fields.Minute!.Focus(NavigationMethod.Tab);
            Type(window, "75");

            fields.Time = new TimeModel(9, 30, false);
            Dispatcher.UIThread.RunJobs();

            Assert.That((fields.Minute.Text, fields.MinuteSupportingText, fields.Classes.Contains(TimeInputFields.MinuteErrorPseudoClass)),
                Is.EqualTo(("30", "Minute", false)));
        }

        [AvaloniaTest]
        public void It_changes_the_hour_with_AM_and_PM()
        {
            var (_, fields) = Show(new TimeModel(14, 5, false));
            var changed = 0;
            fields.TimeChanged += (_, _) => changed++;

            Part<ToggleButton>(fields, PeriodSelector.AmPart).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            Assert.That((fields.Time.Hour, changed), Is.EqualTo((2, 1)));
        }
    }
}
