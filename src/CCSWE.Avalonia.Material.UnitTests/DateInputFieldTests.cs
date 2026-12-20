using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class DateInputFieldTests
{
    private static (Window Window, DateInputField Field) Show(string culture = "en-US", Action<CalendarModel>? configure = null)
    {
        var model = new CalendarModel(CultureInfo.GetCultureInfo(culture));
        configure?.Invoke(model);
        var field = new DateInputField(model) { Label = "Date" };
        var window = new Window { Width = 400, Height = 300, Content = new StackPanel { Children = { field, new Button { Content = "After" } } } };
        window.Show();
        field.Focus();
        Dispatcher.UIThread.RunJobs();
        return (window, field);
    }

    private static void Type(Window window, string text)
    {
        foreach (var c in text)
        {
            window.KeyTextInput(c.ToString());
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static IEnumerable<object>? Errors(Control field) => DataValidationErrors.GetErrors(field);

    public class When_Typing : DateInputFieldTests
    {
        [AvaloniaTest]
        public void It_inserts_the_delimiters_as_the_digits_before_them_complete()
        {
            var (window, field) = Show();

            Type(window, "1225");
            Assert.That(field.Text, Is.EqualTo("12/25/"));

            Type(window, "2026");
            Assert.That(field.Text, Is.EqualTo("12/25/2026"));
            Assert.That(field.CaretIndex, Is.EqualTo(10));
        }

        [AvaloniaTest]
        public void It_takes_a_native_keyboards_digits_as_ascii()
        {
            var (window, field) = Show();

            Type(window, "۱۲۲۵۲۰۲۶");

            Assert.That((field.Text, field.Date), Is.EqualTo(("12/25/2026", (DateOnly?)new DateOnly(2026, 12, 25))));
        }

        [AvaloniaTest]
        public void It_keeps_the_native_digits_of_pasted_text_as_ascii()
        {
            var (_, field) = Show();

            field.Text = "١٢/٢٥/٢٠٢٦";
            Dispatcher.UIThread.RunJobs();

            Assert.That((field.Text, field.Date), Is.EqualTo(("12/25/2026", (DateOnly?)new DateOnly(2026, 12, 25))));
        }

        [AvaloniaTest]
        public void It_uses_the_culture_pattern()
        {
            var (window, field) = Show("de-DE");

            Type(window, "25122026");

            Assert.That(field.Text, Is.EqualTo("25.12.2026"));
            Assert.That(field.Date, Is.EqualTo(new DateOnly(2026, 12, 25)));
        }

        [AvaloniaTest]
        public void It_ignores_typed_non_digits()
        {
            var (window, field) = Show();

            Type(window, "1a2-/");

            Assert.That(field.Text, Is.EqualTo("12/"));
        }

        [AvaloniaTest]
        public void It_keeps_eight_digits()
        {
            var (window, field) = Show();

            Type(window, "122520269");

            Assert.That(field.Text, Is.EqualTo("12/25/2026"));
        }

        [AvaloniaTest]
        public void It_keeps_the_digits_of_pasted_text()
        {
            var (_, field) = Show();

            field.Text = "Dec 12-25 2026!";
            Dispatcher.UIThread.RunJobs();

            Assert.That(field.Text, Is.EqualTo("12/25/2026"));
            Assert.That(field.Date, Is.EqualTo(new DateOnly(2026, 12, 25)));
        }

        [AvaloniaTest]
        public void It_raises_DateChanged_when_the_date_completes()
        {
            var (window, field) = Show();
            var raised = 0;
            field.DateChanged += (_, _) => raised++;

            Type(window, "1225202");
            Assert.That(raised, Is.Zero);

            Type(window, "6");
            Assert.That(raised, Is.EqualTo(1));
        }
    }

    public class When_Validating : DateInputFieldTests
    {
        [AvaloniaTest]
        public void It_shows_the_pattern_error_for_an_impossible_date()
        {
            var (window, field) = Show();

            Type(window, "02302027");

            Assert.That(field.Error, Is.EqualTo(DateInputError.Pattern));
            Assert.That(field.Date, Is.Null);
            Assert.That(Errors(field), Is.EqualTo(new[] { "Date does not match expected pattern: MM/DD/YYYY" }));
        }

        [AvaloniaTest]
        public void It_shows_the_year_range_error()
        {
            var (window, field) = Show();

            Type(window, "01011800");

            Assert.That(field.Error, Is.EqualTo(DateInputError.YearRange));
            Assert.That(Errors(field), Is.EqualTo(new[] { "Date out of expected year range 1900 - 2100" }));
        }

        [AvaloniaTest]
        public void It_shows_the_not_allowed_error()
        {
            var (window, field) = Show(configure: m => m.DateFilter = d => d.DayOfWeek != DayOfWeek.Sunday);

            Type(window, "12062026");

            Assert.That(field.Error, Is.EqualTo(DateInputError.NotAllowed));
            Assert.That(field.Date, Is.Null);
            Assert.That(Errors(field), Is.EqualTo(new[] { "Date not allowed: 12/06/2026" }));
        }

        [AvaloniaTest]
        public void It_shows_the_invalid_range_error_before_NotBefore_and_rechecks_when_it_changes()
        {
            var (window, field) = Show();
            field.NotBefore = new DateOnly(2026, 12, 18);

            Type(window, "12172026");

            Assert.That(field.Error, Is.EqualTo(DateInputError.InvalidRange));
            Assert.That(field.Date, Is.Null);
            Assert.That(Errors(field), Is.EqualTo(new[] { "Invalid date range input" }));

            field.NotBefore = new DateOnly(2026, 12, 1);

            Assert.That(field.Error, Is.EqualTo(DateInputError.None));
            Assert.That(field.Date, Is.EqualTo(new DateOnly(2026, 12, 17)));
        }

        [AvaloniaTest]
        public void It_shows_no_error_for_incomplete_text_until_focus_leaves()
        {
            var (window, field) = Show();

            Type(window, "1225");
            Assert.That(DataValidationErrors.GetHasErrors(field), Is.False);

            ((StackPanel)window.Content!).Children[1].Focus();
            Dispatcher.UIThread.RunJobs();

            Assert.That(Errors(field), Is.EqualTo(new[] { "Date does not match expected pattern: MM/DD/YYYY" }));
        }

        [AvaloniaTest]
        public void It_clears_the_error_when_the_text_becomes_valid()
        {
            var (window, field) = Show();
            Type(window, "02302027");

            field.Date = new DateOnly(2027, 2, 28);

            Assert.That(field.Text, Is.EqualTo("02/28/2027"));
            Assert.That(DataValidationErrors.GetHasErrors(field), Is.False);
        }
    }

    public class When_Showing_Its_Label : DateInputFieldTests
    {
        [AvaloniaTest]
        public void It_shows_the_label_unfocused_and_the_pattern_focused()
        {
            var (window, field) = Show();
            Assert.That(field.PlaceholderText, Is.EqualTo("MM/DD/YYYY"));

            ((StackPanel)window.Content!).Children[1].Focus();
            Dispatcher.UIThread.RunJobs();

            Assert.That(field.PlaceholderText, Is.EqualTo("Date"));
            Assert.That(AutomationProperties.GetName(field), Is.EqualTo("Date, MM/DD/YYYY"));
        }
    }
}
