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
public class MaterialTimePickerTests
{
    private static readonly TimeOnly Selected = new(14, 5);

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

    private static TimePickerContent? Dialog(Window window) => window.GetVisualDescendants().OfType<TimePickerContent>().SingleOrDefault();

    private static object? Focused(Visual visual) => TopLevel.GetTopLevel(visual)!.FocusManager!.GetFocusedElement();

    private static T Part<T>(Control root, string name) where T : Control =>
        root.GetVisualDescendants().OfType<T>().First(c => c.Name == name);

    private static void Press(Window window, Key key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPress(key, modifiers, PhysicalKey.None, null);
        window.KeyRelease(key, modifiers, PhysicalKey.None, null);
        Dispatcher.UIThread.RunJobs();
    }

    private static (Window Window, MaterialTimePicker Picker) Show(Action<MaterialTimePicker>? configure = null)
    {
        var picker = new MaterialTimePicker();
        configure?.Invoke(picker);
        var window = new Window { Width = 600, Height = 800, Content = new StackPanel { Children = { picker, new Button { Content = "After" } } } };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, picker);
    }

    public class When_Showing : MaterialTimePickerTests
    {
        [AvaloniaTest]
        public void It_shows_the_time_in_the_culture()
        {
            var (_, picker) = Show(p => p.SelectedTime = Selected);

            Assert.That(picker.TextBox!.Text, Is.EqualTo("2:05\u202FPM"));
        }

        [AvaloniaTest]
        public void It_shows_24_hour_time_when_asked()
        {
            var (_, picker) = Show(p => p.SelectedTime = Selected);

            picker.Is24Hour = true;

            Assert.That(picker.TextBox!.Text, Is.EqualTo("14:05"));
        }

        [AvaloniaTest]
        public void It_shows_its_label_and_copies_the_variant_class()
        {
            var (_, picker) = Show(p => p.Classes.Add("Filled"));

            Assert.That((picker.TextBox!.Text, picker.TextBox.PlaceholderText, AutomationProperties.GetName(picker.TextBox),
                    picker.TextBox.Classes.Contains("Filled")),
                Is.EqualTo(((string?)null, "Time", "Time", true)));
        }
    }

    public class When_Opening : MaterialTimePickerTests
    {
        [AvaloniaTest]
        public void It_opens_from_a_click_on_the_field_with_its_settings()
        {
            var (window, picker) = Show(p =>
            {
                p.SelectedTime = Selected;
                p.Is24Hour = true;
                p.InputMode = MaterialTimeInputMode.Text;
            });
            var box = picker.TextBox!;
            var center = box.TranslatePoint(new Point(20, box.Bounds.Height / 2), window)!.Value;

            window.MouseDown(center, MouseButton.Left);
            window.MouseUp(center, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            var dialog = Dialog(window);

            Assert.That((picker.IsDropDownOpen, dialog?.InputMode, dialog?.Input?.Hour?.Text),
                Is.EqualTo((true, (MaterialTimeInputMode?)MaterialTimeInputMode.Text, "14")));
        }

        [AvaloniaTest]
        public void It_stays_closed_when_the_press_is_released_off_the_field()
        {
            var (window, picker) = Show();
            var box = picker.TextBox!;
            var start = box.TranslatePoint(new Point(20, box.Bounds.Height / 2), window)!.Value;

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(new Point(start.X, start.Y + 200));
            window.MouseUp(new Point(start.X, start.Y + 200), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.That((Dialog(window), picker.IsDropDownOpen), Is.EqualTo(((TimePickerContent?)null, false)));
        }

        [TestCase(Key.Enter, RawInputModifiers.None)]
        [TestCase(Key.Space, RawInputModifiers.None)]
        [TestCase(Key.Down, RawInputModifiers.Alt)]
        [AvaloniaTest]
        public void It_opens_from_the_keyboard(Key key, RawInputModifiers modifiers)
        {
            var (window, picker) = Show();
            picker.TextBox!.Focus();

            Press(window, key, modifiers);

            Assert.That(Dialog(window), Is.Not.Null);
        }

        [AvaloniaTest]
        public void It_writes_back_on_OK_and_returns_focus_to_the_field()
        {
            var (window, picker) = Show(p => p.SelectedTime = Selected);
            var changed = 0;
            (TimeOnly?, TimeOnly?) values = default;
            picker.SelectedTimeChanged += (_, e) =>
            {
                changed++;
                values = (e.OldValue, e.NewValue);
            };
            picker.TextBox!.Focus();

            Click(Part<Button>(picker, MaterialTimePicker.ButtonPart));
            Dispatcher.UIThread.RunJobs();
            Click(Part<Button>(Dialog(window)!.Period!, PeriodSelector.AmPart));
            Click(Part<Button>(window, PickerDialogSurface.ConfirmButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That((picker.SelectedTime, changed, picker.IsDropDownOpen, Focused(window) == picker.TextBox),
                Is.EqualTo(((TimeOnly?)new TimeOnly(2, 5), 1, false, true)));
            Assert.That(values, Is.EqualTo(((TimeOnly?)Selected, (TimeOnly?)new TimeOnly(2, 5))));
        }

        [AvaloniaTest]
        public void It_keeps_the_time_on_Cancel()
        {
            var (window, picker) = Show(p => p.SelectedTime = Selected);

            Click(Part<Button>(picker, MaterialTimePicker.ButtonPart));
            Dispatcher.UIThread.RunJobs();
            Click(Part<Button>(Dialog(window)!.Period!, PeriodSelector.AmPart));
            Click(Part<Button>(window, PickerDialogSurface.CancelButtonPart));
            Dispatcher.UIThread.RunJobs();

            Assert.That(picker.SelectedTime, Is.EqualTo(Selected));
        }

        [AvaloniaTest]
        public void It_closes_the_dialog_when_IsDropDownOpen_is_cleared()
        {
            var (window, picker) = Show(p => p.SelectedTime = Selected);
            picker.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            picker.IsDropDownOpen = false;
            Dispatcher.UIThread.RunJobs();

            Assert.That((Dialog(window), picker.SelectedTime), Is.EqualTo(((TimePickerContent?)null, (TimeOnly?)Selected)));
        }
    }
}
