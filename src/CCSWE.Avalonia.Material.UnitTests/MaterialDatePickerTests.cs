using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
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
            var raised = new List<(DateOnly?, DateOnly?)>();
            picker.SelectedDateChanged += (_, e) => raised.Add((e.OldValue, e.NewValue));
            picker.TextBox!.Focus();

            Type(window, "12252026");

            Assert.That(picker.SelectedDate, Is.EqualTo(new DateOnly(2026, 12, 25)));
            Assert.That(raised, Is.EqualTo(new[] { ((DateOnly?)null, (DateOnly?)new DateOnly(2026, 12, 25)) }));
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
            picker.TextBox!.Focus();
            picker.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            var dialog = Dialog(window)!;

            Click(dialog.Calendar!.CurrentGrid!.DayFor(new DateOnly(2026, 12, 24))!);
            Click(Part<Button>(dialog, PickerDialogSurface.ConfirmButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That(picker.SelectedDate, Is.EqualTo(new DateOnly(2026, 12, 24)));
            Assert.That(picker.TextBox.Text, Is.EqualTo("12/24/2026"));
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

    public class When_Docked : MaterialDatePickerTests
    {
        private static MaterialCalendar Calendar(MaterialDatePicker picker) => (MaterialCalendar)Surface(picker).Content!;

        private static void Escape(Control source)
        {
            source.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape, Source = source });
            Dispatcher.UIThread.RunJobs();
        }

        private static (Window Window, MaterialDatePicker Picker) Open(Action<MaterialDatePicker>? configure = null)
        {
            var (window, picker) = Show(p =>
            {
                p.Mode = MaterialDatePickerMode.Docked;
                p.SelectedDate = Selected;
                configure?.Invoke(p);
            });
            Click(Part<Button>(picker, MaterialDatePicker.ButtonPart));
            Dispatcher.UIThread.RunJobs();
            return (window, picker);
        }

        private static void Pick(MaterialDatePicker picker, DateOnly date)
        {
            Click(Calendar(picker).CurrentGrid!.DayFor(date)!);
            Dispatcher.UIThread.RunJobs();
        }

        private static Popup Popup(MaterialDatePicker picker) => Part<Popup>(picker, MaterialDatePicker.PopupPart);

        private static PickerDialogSurface Surface(MaterialDatePicker picker) => (PickerDialogSurface)Popup(picker).Child!;

        [AvaloniaTest]
        public void It_disables_OK_for_a_date_the_rules_dont_allow()
        {
            var (_, picker) = Open(p => p.IsDateSelectable = d => d != Selected);

            Assert.That(Surface(picker).IsConfirmEnabled, Is.False);
        }

        [AvaloniaTest]
        public void It_opens_the_popup_on_the_date_with_focus_on_it()
        {
            var (window, picker) = Open();
            var calendar = Calendar(picker);

            Assert.That((Popup(picker).IsOpen, Dialog(window), calendar.SelectedDate, calendar.DisplayDate.Month,
                    (Focused(picker) as MonthGridDay)?.Date),
                Is.EqualTo((true, (DatePickerContent?)null, (DateOnly?)Selected, 12, (DateOnly?)Selected)));
        }

        [AvaloniaTest]
        public void It_applies_the_date_rules()
        {
            var (_, picker) = Open(p =>
            {
                p.MaxDate = new DateOnly(2026, 12, 20);
                p.IsDateSelectable = d => d.Day != 17;
            });
            var grid = Calendar(picker).CurrentGrid!;

            Assert.That((grid.DayFor(new DateOnly(2026, 12, 17))!.IsEnabled, grid.DayFor(new DateOnly(2026, 12, 21))!.IsEnabled,
                    grid.DayFor(new DateOnly(2026, 12, 16))!.IsEnabled),
                Is.EqualTo((false, false, true)));
        }

        [AvaloniaTest]
        public void It_writes_back_on_OK_and_returns_focus_to_the_field()
        {
            var (_, picker) = Show(p =>
            {
                p.Mode = MaterialDatePickerMode.Docked;
                p.SelectedDate = Selected;
            });
            picker.TextBox!.Focus();
            picker.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            Pick(picker, new DateOnly(2026, 12, 24));
            Click(Part<Button>(Surface(picker), PickerDialogSurface.ConfirmButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That((picker.SelectedDate, Popup(picker).IsOpen, picker.IsDropDownOpen, Focused(picker) == picker.TextBox),
                Is.EqualTo(((DateOnly?)new DateOnly(2026, 12, 24), false, false, true)));
        }

        [AvaloniaTest]
        public void It_keeps_the_date_on_Cancel()
        {
            var (_, picker) = Open();

            Pick(picker, new DateOnly(2026, 12, 24));
            Click(Part<Button>(Surface(picker), PickerDialogSurface.CancelButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That((picker.SelectedDate, Popup(picker).IsOpen), Is.EqualTo(((DateOnly?)Selected, false)));
        }

        [AvaloniaTest]
        public void It_enables_OK_only_with_a_selection()
        {
            var (_, picker) = Open(p => p.SelectedDate = null);
            var before = Surface(picker).IsConfirmEnabled;

            Pick(picker, new DateOnly(2026, 12, 24));

            Assert.That((before, Surface(picker).IsConfirmEnabled), Is.EqualTo((false, true)));
        }

        [AvaloniaTest]
        public void It_closes_on_Escape_and_keeps_the_date()
        {
            var (_, picker) = Open();
            Pick(picker, new DateOnly(2026, 12, 24));

            Escape(Calendar(picker).CurrentGrid!.DayFor(new DateOnly(2026, 12, 24))!);

            Assert.That((picker.SelectedDate, Popup(picker).IsOpen, picker.IsDropDownOpen), Is.EqualTo(((DateOnly?)Selected, false, false)));
        }

        [AvaloniaTest]
        public void It_closes_only_the_year_menu_on_Escape()
        {
            var (_, picker) = Open();
            var calendar = Calendar(picker);
            calendar.SetMenuOpen(MaterialCalendar.YearMenuPseudoClass);
            Dispatcher.UIThread.RunJobs();

            Escape(calendar);

            Assert.That((calendar.Classes.Contains(MaterialCalendar.YearMenuPseudoClass), Popup(picker).IsOpen), Is.EqualTo((false, true)));
        }

        [AvaloniaTest]
        public void It_reopens_on_the_days_after_a_menu_was_left_open()
        {
            var (_, picker) = Open();
            Calendar(picker).SetMenuOpen(MaterialCalendar.YearMenuPseudoClass);
            Click(Part<Button>(Surface(picker), PickerDialogSurface.CancelButtonPart));
            Dispatcher.UIThread.RunJobs();

            Click(Part<Button>(picker, MaterialDatePicker.ButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That((Calendar(picker).Classes.Contains(MaterialCalendar.YearMenuPseudoClass), (Focused(picker) as MonthGridDay)?.Date),
                Is.EqualTo((false, (DateOnly?)Selected)));
        }

        [AvaloniaTest]
        public void It_closes_when_IsDropDownOpen_is_cleared()
        {
            var (_, picker) = Open();

            picker.IsDropDownOpen = false;
            Dispatcher.UIThread.RunJobs();

            Assert.That((Popup(picker).IsOpen, picker.SelectedDate), Is.EqualTo((false, (DateOnly?)Selected)));
        }

        [AvaloniaTest]
        public void It_reports_closed_after_a_light_dismiss()
        {
            var (_, picker) = Open();
            Pick(picker, new DateOnly(2026, 12, 24));

            Popup(picker).Close();
            Dispatcher.UIThread.RunJobs();

            Assert.That((picker.IsDropDownOpen, picker.SelectedDate), Is.EqualTo((false, (DateOnly?)Selected)));
        }

        [AvaloniaTest]
        public void It_closes_on_Back()
        {
            var (window, picker) = Open();
            var back = new RoutedEventArgs(TopLevel.BackRequestedEvent);

            window.RaiseEvent(back);
            Dispatcher.UIThread.RunJobs();

            Assert.That((back.Handled, Popup(picker).IsOpen, picker.IsDropDownOpen), Is.EqualTo((true, false, false)));
        }

        [AvaloniaTest]
        public void It_consumes_the_Back_that_follows_its_Escape_on_Android()
        {
            BackAfterEscape.IsAndroid = () => true;
            try
            {
                var (window, picker) = Open();
                Escape(Calendar(picker).CurrentGrid!.DayFor(Selected)!);
                var back = new RoutedEventArgs(TopLevel.BackRequestedEvent);

                window.RaiseEvent(back);

                Assert.That((back.Handled, Popup(picker).IsOpen), Is.EqualTo((true, false)));
            }
            finally
            {
                BackAfterEscape.IsAndroid = OperatingSystem.IsAndroid;
            }
        }

        [AvaloniaTest]
        public void It_closes_only_the_menu_on_Android_Back()
        {
            BackAfterEscape.IsAndroid = () => true;
            try
            {
                var (window, picker) = Open();
                var calendar = Calendar(picker);
                calendar.SetMenuOpen(MaterialCalendar.YearMenuPseudoClass);
                Dispatcher.UIThread.RunJobs();
                Escape(calendar);
                var back = new RoutedEventArgs(TopLevel.BackRequestedEvent);

                window.RaiseEvent(back);
                Dispatcher.UIThread.RunJobs();

                Assert.That((back.Handled, calendar.Classes.Contains(MaterialCalendar.YearMenuPseudoClass), Popup(picker).IsOpen),
                    Is.EqualTo((true, false, true)));
            }
            finally
            {
                BackAfterEscape.IsAndroid = OperatingSystem.IsAndroid;
            }
        }
    }
}
