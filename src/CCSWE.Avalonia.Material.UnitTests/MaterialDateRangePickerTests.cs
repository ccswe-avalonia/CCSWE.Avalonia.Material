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
public class MaterialDateRangePickerTests
{
    private static readonly DateOnly End = new(2026, 12, 22);
    private static readonly DateOnly Start = new(2026, 12, 8);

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

    private static MonthGridDay Day(DateRangePickerContent content, DateOnly date) =>
        content.Calendar!.RealizedMonths.Select(m => m.Grid.DayFor(date)).OfType<MonthGridDay>().First();

    private static DateRangePickerContent? Dialog(Window window) => window.GetVisualDescendants().OfType<DateRangePickerContent>().SingleOrDefault();

    private static object? Focused(Visual visual) => TopLevel.GetTopLevel(visual)!.FocusManager!.GetFocusedElement();

    private static T Part<T>(Control root, string name) where T : Control =>
        root.GetVisualDescendants().OfType<T>().First(c => c.Name == name);

    private static (Window Window, MaterialDateRangePicker Picker) Show(Action<MaterialDateRangePicker>? configure = null, double width = 600)
    {
        var picker = new MaterialDateRangePicker { Width = width };
        configure?.Invoke(picker);
        var window = new Window { Width = 1000, Height = 800, Content = new StackPanel { Children = { picker, new Button { Content = "After" } } } };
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

    public class When_Typing : MaterialDateRangePickerTests
    {
        [AvaloniaTest]
        public void It_sets_the_range_from_typed_dates()
        {
            var (window, picker) = Show();
            var raised = 0;
            picker.SelectedRangeChanged += (_, _) => raised++;

            picker.StartTextBox!.Focus();
            Type(window, "12082026");
            picker.EndTextBox!.Focus();
            Type(window, "12222026");

            Assert.That((picker.SelectedStartDate, picker.SelectedEndDate), Is.EqualTo(((DateOnly?)Start, (DateOnly?)End)));
            Assert.That(raised, Is.EqualTo(2));
        }

        [AvaloniaTest]
        public void It_shows_the_error_for_an_end_before_the_start_and_keeps_the_end()
        {
            var (window, picker) = Show(p =>
            {
                p.SelectedStartDate = Start;
                p.SelectedEndDate = End;
            });
            picker.EndTextBox!.Focus();
            picker.EndTextBox.Text = string.Empty;
            Dispatcher.UIThread.RunJobs();
            Assert.That(picker.SelectedEndDate, Is.Null, "cleared");

            Type(window, "12012026");

            Assert.That(picker.EndTextBox.Error, Is.EqualTo(DateInputError.InvalidRange));
            Assert.That(picker.SelectedEndDate, Is.Null);
        }

        [AvaloniaTest]
        public void It_clears_the_end_error_when_the_start_moves_before_it()
        {
            var (window, picker) = Show(p => p.SelectedStartDate = End);
            picker.EndTextBox!.Focus();
            Type(window, "12082026");
            var before = picker.SelectedEndDate;

            picker.SelectedStartDate = new DateOnly(2026, 12, 1);

            Assert.That((before, picker.SelectedEndDate, picker.EndTextBox.Error), Is.EqualTo(((DateOnly?)null, (DateOnly?)Start, DateInputError.None)));
        }

        [AvaloniaTest]
        public void It_raises_one_event_when_a_new_start_makes_the_typed_end_valid()
        {
            var (window, picker) = Show(p => p.SelectedStartDate = Start);
            picker.EndTextBox!.Focus();
            Type(window, "12012026");
            var raised = 0;
            picker.SelectedRangeChanged += (_, _) => raised++;

            picker.SelectedStartDate = new DateOnly(2026, 11, 1);

            Assert.That((raised, picker.SelectedEndDate), Is.EqualTo((1, (DateOnly?)new DateOnly(2026, 12, 1))));
        }

        [AvaloniaTest]
        public void It_labels_the_fields_and_copies_the_variant_class()
        {
            var (_, picker) = Show(p => p.Classes.Add("Filled"));

            Assert.Multiple(() =>
            {
                Assert.That((picker.StartTextBox!.Label, picker.EndTextBox!.Label), Is.EqualTo(("Start date", "End date")));
                Assert.That(picker.StartTextBox.Classes.Contains("Filled") && picker.EndTextBox.Classes.Contains("Filled"), Is.True);
            });
        }
    }

    public class When_Laid_Out : MaterialDateRangePickerTests
    {
        [AvaloniaTest]
        [TestCase(600, false)]
        [TestCase(300, true)]
        public void It_stacks_the_fields_when_narrow(double width, bool stacked)
        {
            var (_, picker) = Show(width: width);

            Assert.That(picker.Classes.Contains(MaterialDateRangePicker.StackedPseudoClass), Is.EqualTo(stacked));
            Assert.That(picker.EndTextBox!.Bounds.Top > picker.StartTextBox!.Bounds.Top, Is.EqualTo(stacked));
            Assert.That(picker.EndTextBox.Bounds.Left > picker.StartTextBox.Bounds.Left, Is.EqualTo(!stacked));
        }
    }

    public class When_Opening : MaterialDateRangePickerTests
    {
        [AvaloniaTest]
        public void It_opens_the_picker_from_the_button_with_its_settings()
        {
            var (window, picker) = Show(p =>
            {
                p.SelectedStartDate = Start;
                p.SelectedEndDate = End;
                p.InputMode = MaterialDateInputMode.Input;
            });

            Click(Part<Button>(picker, MaterialDateRangePicker.ButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That(picker.IsDropDownOpen, Is.True);
            Assert.That(Dialog(window)!.InputMode, Is.EqualTo(MaterialDateInputMode.Input));
            Assert.That(Dialog(window)!.Selection, Is.EqualTo(new MaterialDateRange(Start, End)));
        }

        [AvaloniaTest]
        public void It_opens_on_Alt_Down()
        {
            var (window, picker) = Show();
            picker.StartTextBox!.Focus();

            window.KeyPress(Key.Down, RawInputModifiers.Alt, PhysicalKey.None, null);
            Dispatcher.UIThread.RunJobs();

            Assert.That(Dialog(window), Is.Not.Null);
        }

        [AvaloniaTest]
        public void It_writes_both_dates_on_OK_with_one_event_and_returns_focus()
        {
            var (window, picker) = Show(p =>
            {
                p.SelectedStartDate = new DateOnly(2026, 11, 2);
                p.SelectedEndDate = new DateOnly(2026, 11, 5);
            });
            var raised = 0;
            MaterialDateRangeChangedEventArgs? args = null;
            picker.SelectedRangeChanged += (_, e) =>
            {
                raised++;
                args = e;
            };
            picker.StartTextBox!.Focus();
            picker.DisplayDate = Start;
            picker.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            var dialog = Dialog(window)!;

            Click(Day(dialog, Start));
            Click(Day(dialog, End));
            Click(Part<Button>(dialog, PickerDialogSurface.ConfirmButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.Multiple(() =>
            {
                Assert.That((picker.SelectedStartDate, picker.SelectedEndDate), Is.EqualTo(((DateOnly?)Start, (DateOnly?)End)));
                Assert.That((picker.StartTextBox.Text, picker.EndTextBox!.Text), Is.EqualTo(("12/08/2026", "12/22/2026")));
                Assert.That(raised, Is.EqualTo(1));
                Assert.That((args!.OldStartDate, args.OldEndDate, args.NewStartDate, args.NewEndDate),
                    Is.EqualTo(((DateOnly?)new DateOnly(2026, 11, 2), (DateOnly?)new DateOnly(2026, 11, 5), (DateOnly?)Start, (DateOnly?)End)));
                Assert.That(picker.IsDropDownOpen, Is.False);
                Assert.That(Focused(window), Is.SameAs(picker.StartTextBox));
            });
        }

        [AvaloniaTest]
        public void It_leaves_focus_off_the_fields_after_a_tap_on_the_button()
        {
            var (window, picker) = Show();
            picker.EndTextBox!.Focus(NavigationMethod.Pointer); // pressing the button focuses the field around it

            Click(Part<Button>(picker, MaterialDateRangePicker.ButtonPart));
            Dispatcher.UIThread.RunJobs();
            Click(Part<Button>(Dialog(window)!, PickerDialogSurface.CancelButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That(Focused(window), Is.Not.SameAs(picker.StartTextBox).And.Not.SameAs(picker.EndTextBox));
        }

        [AvaloniaTest]
        public void It_raises_nothing_when_OK_confirms_the_same_range_and_rewrites_incomplete_text()
        {
            var (window, picker) = Show(p =>
            {
                p.SelectedStartDate = Start;
                p.SelectedEndDate = End;
            });
            picker.StartTextBox!.Focus();
            picker.StartTextBox.Text = "12/0";
            Dispatcher.UIThread.RunJobs();
            var raised = 0;
            picker.SelectedRangeChanged += (_, _) => raised++;
            picker.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            Click(Part<Button>(Dialog(window)!, PickerDialogSurface.ConfirmButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That((raised, picker.StartTextBox.Text), Is.EqualTo((0, "12/08/2026")));
        }

        [AvaloniaTest]
        public void It_keeps_the_dates_on_Cancel()
        {
            var (window, picker) = Show(p =>
            {
                p.SelectedStartDate = Start;
                p.SelectedEndDate = End;
            });
            picker.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            Click(Part<Button>(Dialog(window)!, PickerDialogSurface.CancelButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That((picker.SelectedStartDate, picker.SelectedEndDate), Is.EqualTo(((DateOnly?)Start, (DateOnly?)End)));
            Assert.That(picker.IsDropDownOpen, Is.False);
        }

        [AvaloniaTest]
        public void It_closes_the_picker_when_IsDropDownOpen_is_cleared()
        {
            var (window, picker) = Show();
            picker.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            picker.IsDropDownOpen = false;
            Dispatcher.UIThread.RunJobs();

            Assert.That(Dialog(window), Is.Null);
        }

        [AvaloniaTest]
        public void It_opens_without_an_end_before_the_start()
        {
            var (window, picker) = Show(p => p.SelectedStartDate = End);
            picker.EndTextBox!.Focus();
            Type(window, "12082026");
            picker.SelectedEndDate = Start;

            picker.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            Assert.That(Dialog(window)!.Calendar!.Selection, Is.EqualTo(new RangeSelection(End, null)));
        }
    }
}
