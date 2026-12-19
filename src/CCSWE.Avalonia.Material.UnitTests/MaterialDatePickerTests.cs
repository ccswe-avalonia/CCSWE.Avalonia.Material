using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class MaterialDatePickerTests
{
    private static readonly DateOnly Selected = new(2026, 12, 18);

    private CultureInfo? _culture;

    [SetUp]
    public void UseEnglish()
    {
        _culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
    }

    [TearDown]
    public void RestoreCulture() => CultureInfo.CurrentCulture = _culture!;

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static DatePickerContent? Dialog(Window window) => window.GetVisualDescendants().OfType<DatePickerContent>().SingleOrDefault();

    private static object? Focused(Visual visual) => TopLevel.GetTopLevel(visual)!.FocusManager!.GetFocusedElement();

    private static T Part<T>(Control root, string name) where T : Control =>
        root.GetVisualDescendants().OfType<T>().First(c => c.Name == name);

    private static (Window Window, MaterialDatePicker Picker) Show(Action<MaterialDatePicker>? configure = null)
    {
        var picker = new MaterialDatePicker();
        configure?.Invoke(picker);
        var window = new Window { Width = 600, Height = 800, Content = new StackPanel { Children = { picker, new Button { Content = "After" } } } };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, picker);
    }

    private static void Type(Window window, string text)
    {
        foreach (var c in text)
        {
            window.KeyTextInput(c.ToString());
            Dispatcher.UIThread.RunJobs();
        }
    }

    public class When_Typing : MaterialDatePickerTests
    {
        [AvaloniaTest]
        public void It_sets_the_date_from_a_valid_entry_and_raises_the_event()
        {
            var (window, picker) = Show();
            var raised = 0;
            picker.SelectedDateChanged += (_, _) => raised++;
            picker.TextBox!.Focus();

            Type(window, "12252026");

            Assert.That(picker.SelectedDate, Is.EqualTo(new DateOnly(2026, 12, 25)));
            Assert.That(raised, Is.EqualTo(1));
        }

        [AvaloniaTest]
        public void It_keeps_the_date_and_shows_an_error_for_invalid_text()
        {
            var (window, picker) = Show(p =>
            {
                p.SelectedDate = Selected;
                p.IsDateSelectable = d => d.DayOfWeek != DayOfWeek.Sunday;
            });
            picker.TextBox!.Focus();
            picker.TextBox.Text = string.Empty;
            Dispatcher.UIThread.RunJobs();
            Assert.That(picker.SelectedDate, Is.Null, "cleared");

            picker.SelectedDate = Selected;
            picker.TextBox.Text = "12062026";
            Dispatcher.UIThread.RunJobs();

            Assert.That(picker.SelectedDate, Is.EqualTo(Selected));
            Assert.That(picker.TextBox.Classes.Contains(":error"), Is.True);
        }

        [AvaloniaTest]
        public void It_shows_a_date_set_in_code()
        {
            var (_, picker) = Show();

            picker.SelectedDate = Selected;

            Assert.That(picker.TextBox!.Text, Is.EqualTo("12/18/2026"));
        }

        [AvaloniaTest]
        public void It_revalidates_when_the_rules_change()
        {
            var (_, picker) = Show(p => p.SelectedDate = Selected);

            picker.MaxDate = new DateOnly(2026, 12, 1);

            Assert.That(picker.TextBox!.Error, Is.EqualTo(DateInputError.NotAllowed));
            Assert.That(picker.SelectedDate, Is.EqualTo(Selected));
        }

        [AvaloniaTest]
        public void It_names_the_field_with_its_label_and_copies_the_variant_class()
        {
            var (_, picker) = Show(p =>
            {
                p.Label = "Birthday";
                p.Classes.Add("Filled");
            });

            Assert.That(AutomationProperties.GetName(picker.TextBox!), Is.EqualTo("Birthday, MM/DD/YYYY"));
            Assert.That(picker.TextBox!.Classes, Does.Contain("Filled"));
        }
    }

    public class When_Opening : MaterialDatePickerTests
    {
        [AvaloniaTest]
        public void It_opens_the_dialog_from_the_button_with_its_settings()
        {
            var (window, picker) = Show(p =>
            {
                p.SelectedDate = Selected;
                p.InputMode = MaterialDateInputMode.Input;
            });

            Click(Part<Button>(picker, MaterialDatePicker.ButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That(picker.IsDropDownOpen, Is.True);
            Assert.That(Dialog(window)!.InputMode, Is.EqualTo(MaterialDateInputMode.Input));
            Assert.That(Dialog(window)!.Selection, Is.EqualTo(Selected));
        }

        [AvaloniaTest]
        public void It_opens_on_Alt_Down()
        {
            var (window, picker) = Show();
            picker.TextBox!.Focus();

            window.KeyPress(Key.Down, RawInputModifiers.Alt, PhysicalKey.None, null);
            Dispatcher.UIThread.RunJobs();

            Assert.That(Dialog(window), Is.Not.Null);
        }

        [AvaloniaTest]
        public void It_writes_back_on_OK_and_returns_focus_to_the_field()
        {
            var (window, picker) = Show(p => p.SelectedDate = Selected);
            picker.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            var dialog = Dialog(window)!;

            Click(dialog.Calendar!.CurrentGrid!.DayFor(new DateOnly(2026, 12, 24))!);
            Click(Part<Button>(dialog, PickerDialogSurface.ConfirmButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That(picker.SelectedDate, Is.EqualTo(new DateOnly(2026, 12, 24)));
            Assert.That(picker.TextBox!.Text, Is.EqualTo("12/24/2026"));
            Assert.That(picker.IsDropDownOpen, Is.False);
            Assert.That(Focused(window), Is.SameAs(picker.TextBox));
        }

        [AvaloniaTest]
        public void It_keeps_the_date_on_Cancel()
        {
            var (window, picker) = Show(p => p.SelectedDate = Selected);
            picker.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            Click(Part<Button>(Dialog(window)!, PickerDialogSurface.CancelButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That(picker.SelectedDate, Is.EqualTo(Selected));
            Assert.That(picker.IsDropDownOpen, Is.False);
        }

        [AvaloniaTest]
        public void It_closes_the_dialog_when_IsDropDownOpen_is_cleared()
        {
            var (window, picker) = Show(p => p.SelectedDate = Selected);
            picker.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            picker.IsDropDownOpen = false;
            Dispatcher.UIThread.RunJobs();

            Assert.That(Dialog(window), Is.Null);
            Assert.That(picker.SelectedDate, Is.EqualTo(Selected));
        }

        [AvaloniaTest]
        public void It_opens_from_a_flyout_and_writes_back()
        {
            var picker = new MaterialDatePicker { SelectedDate = Selected };
            var flyoutButton = new Button { Content = "Flyout", Flyout = new Flyout { Content = picker } };
            var (window, _) = Show();
            ((StackPanel)window.Content!).Children.Add(flyoutButton);
            flyoutButton.Flyout!.ShowAt(flyoutButton);
            Dispatcher.UIThread.RunJobs();

            picker.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            var dialog = Dialog(window)!;
            Click(dialog.Calendar!.CurrentGrid!.DayFor(new DateOnly(2026, 12, 24))!);
            Click(Part<Button>(dialog, PickerDialogSurface.ConfirmButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That(picker.SelectedDate, Is.EqualTo(new DateOnly(2026, 12, 24)));
        }

        [AvaloniaTest]
        public void It_reports_closed_when_it_cannot_open()
        {
            var picker = new MaterialDatePicker();
            var reported = new List<bool>();
            picker.PropertyChanged += (_, e) =>
            {
                if (e.Property == MaterialDatePicker.IsDropDownOpenProperty)
                {
                    reported.Add(e.GetNewValue<bool>());
                }
            };

            picker.IsDropDownOpen = true;

            Assert.That((picker.IsDropDownOpen, reported.LastOrDefault()), Is.EqualTo((false, false)));
        }

        [AvaloniaTest]
        public void It_opens_one_dialog_at_a_time()
        {
            var (window, picker) = Show();

            picker.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            Click(Part<Button>(picker, MaterialDatePicker.ButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That(window.GetVisualDescendants().OfType<DatePickerContent>().Count(), Is.EqualTo(1));
        }
    }
}
