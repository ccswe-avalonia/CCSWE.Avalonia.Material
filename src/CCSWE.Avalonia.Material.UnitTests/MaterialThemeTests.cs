using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.NUnit;
using Avalonia.Styling;
using CCSWE.Avalonia.Material;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

/// <summary>
/// The theme smoke harness: renders a representative slice of the control surface under
/// <see cref="MaterialTheme"/> in every theme variant and asserts nothing threw and no binding/resource/template warnings were
/// logged. This is the net for the class of runtime bugs the XAML compiler cannot catch (missing
/// <c>DynamicResource</c> keys, broken templates, failed bindings).
/// </summary>
[SuppressMessage("ReSharper", "InconsistentNaming")]
public class MaterialThemeTests
{
    private static IEnumerable<(string Name, Func<Control> Factory)> Controls =>
    [
        ("Button.Filled", () => new Button { Content = "OK", Classes = { "Filled" } }),
        ("Button.Outlined", () => new Button { Content = "OK", Classes = { "Outlined" } }),
        ("Button.Destructive", () => new Button { Content = "Delete", Classes = { "Destructive" } }),
        ("HyperlinkButton", () => new HyperlinkButton { Content = "Docs" }),
        ("MaterialFloatingActionButton.Regular.Primary", () => new MaterialFloatingActionButton { Content = "+" }),
        ("MaterialFloatingActionButton.Small.Secondary", () => new MaterialFloatingActionButton { Content = "+", Size = FloatingActionButtonSize.Small, Color = FloatingActionButtonColor.Secondary }),
        ("MaterialFloatingActionButton.Large.Tertiary", () => new MaterialFloatingActionButton { Content = "+", Size = FloatingActionButtonSize.Large, Color = FloatingActionButtonColor.Tertiary }),
        ("MaterialFloatingActionButton.Regular.Surface", () => new MaterialFloatingActionButton { Content = "+", Color = FloatingActionButtonColor.Surface }),
        ("MaterialCircularProgressIndicator.Determinate", () => new MaterialCircularProgressIndicator { Value = 60 }),
        ("MaterialCircularProgressIndicator.Indeterminate", () => new MaterialCircularProgressIndicator { IsIndeterminate = true }),
        ("MaterialCard", () => new MaterialCard { Content = "Card" }),
        ("MaterialBadge.Dot", () => new MaterialBadge()),
        ("MaterialBadge.Label", () => new MaterialBadge { Content = "1" }),
        ("MaterialBadgedPanel", () => new MaterialBadgedPanel { Children = { new PathIcon(), new MaterialBadge { Content = "1" } } }),
        ("MaterialDivider.Plain", () => new MaterialDivider()),
        ("MaterialDivider.Header", () => new MaterialDivider { Header = "Section" }),
        ("MaterialCalendar", () => new MaterialCalendar()),
        ("MaterialCalendar.Docked", () => new MaterialCalendar { Layout = MaterialCalendarLayout.Docked }),
        ("MaterialCalendar.YearPicker", () => OpenedCalendar(c => c.SetYearPickerOpen(true))),
        ("MaterialCalendar.YearMenu", () => OpenedCalendar(c => c.SetMenuOpen(MaterialCalendar.YearMenuPseudoClass), MaterialCalendarLayout.Docked)),
        ("MaterialDatePicker", () => new MaterialDatePicker { SelectedDate = new DateOnly(2026, 12, 18) }),
        ("MaterialDatePicker.Filled", () => new MaterialDatePicker { Classes = { "Filled" } }),
        ("MaterialDatePicker.Error", () => new MaterialDatePicker { SelectedDate = new DateOnly(2026, 12, 18), MaxDate = new DateOnly(2026, 12, 1) }),
        ("DatePickerContent.Calendar", () => new DatePickerContent(new MaterialDatePickerOptions { SelectedDate = new DateOnly(2026, 12, 18) })),
        ("DatePickerContent.Input", () => new DatePickerContent(new MaterialDatePickerOptions { InputMode = MaterialDateInputMode.Input })),
        ("MaterialTimePicker", () => new MaterialTimePicker { SelectedTime = new TimeOnly(14, 5) }),
        ("MaterialTimePicker.Filled", () => new MaterialTimePicker { Classes = { "Filled" }, Is24Hour = true }),
        ("TimePickerContent.Dial", () => new TimePickerContent(new MaterialTimePickerOptions { SelectedTime = new TimeOnly(14, 5), Is24Hour = false })),
        ("TimePickerContent.Dial24", () => new TimePickerContent(new MaterialTimePickerOptions { SelectedTime = new TimeOnly(14, 5), Is24Hour = true })),
        ("TimePickerContent.Text", () => new TimePickerContent(new MaterialTimePickerOptions { InputMode = MaterialTimeInputMode.Text, Is24Hour = false })),
        ("TimePickerContent.Text24", () => new TimePickerContent(new MaterialTimePickerOptions { InputMode = MaterialTimeInputMode.Text, Is24Hour = true })),
        ("MaterialDateRangePicker", () => new MaterialDateRangePicker { SelectedStartDate = new DateOnly(2026, 12, 8), SelectedEndDate = new DateOnly(2026, 12, 22) }),
        ("MaterialDateRangePicker.Filled", () => new MaterialDateRangePicker { Classes = { "Filled" }, Width = 280 }),
        ("DateRangePickerContent.Calendar", () => new DateRangePickerContent(new MaterialDateRangePickerOptions { SelectedStartDate = new DateOnly(2026, 12, 8), SelectedEndDate = new DateOnly(2026, 12, 22) })),
        ("DateRangePickerContent.Input", () => new DateRangePickerContent(new MaterialDateRangePickerOptions { InputMode = MaterialDateInputMode.Input })),
        ("PickerDialogSurface.Header", () => new PickerDialogSurface { Title = "Select date", Headline = "Dec 18", ModeToggle = new Button(), Content = new TextBlock() }),
        ("PickerDialogSurface.Actions", () => new PickerDialogSurface { Title = "Select time", ModeToggle = new Button(), ModeTogglePlacement = PickerModeTogglePlacement.Actions, IsConfirmEnabled = false }),
        ("PickerDialogSurface.Landscape", () => new PickerDialogSurface { Classes = { "Range", "FullScreen", "Landscape" }, Title = "Select dates", Headline = "Start date – End date", ModeToggle = new Button(), Content = new TextBlock() }),
        ("PickerDialogSurface.FullScreen", () => new PickerDialogSurface { Classes = { "Range", "FullScreen" }, Title = "Select dates", Headline = "Start date – End date", ModeToggle = new Button(), Content = new TextBlock() }),
        ("CheckBox", () => new CheckBox { Content = "Check" }),
        ("CheckBox.Checked", () => new CheckBox { Content = "Check", IsChecked = true }),
        ("CheckBox.Indeterminate", () => new CheckBox { Content = "Check", IsThreeState = true, IsChecked = null }),
        ("RadioButton", () => new RadioButton { Content = "Radio" }),
        ("ToggleButton", () => new ToggleButton { Content = "Toggle" }),
        ("ToggleSwitch", () => new ToggleSwitch { Content = "Switch" }),
        ("TextBox", () => new TextBox { Text = "Text" }),
        ("ComboBox", () => new ComboBox { ItemsSource = new[] { "One", "Two" }, SelectedIndex = 0 }),
        ("Slider", () => new Slider { Minimum = 0, Maximum = 100, Value = 50 }),
        ("ProgressBar", () => new ProgressBar { Value = 60 }),
        ("ListBox", () => new ListBox { ItemsSource = new[] { "One", "Two" } }),
        ("TabControl", () => new TabControl { Items = { new TabItem { Header = "Tab", Content = "Body" } } }),
        ("Expander", () => new Expander { Header = "Header", Content = "Body" }),
        ("Menu", () => new Menu { Items = { new MenuItem { Header = "File" } } }),
        ("CalendarDatePicker", () => new CalendarDatePicker()),
        ("CalendarDatePicker.Open", () => new CalendarDatePicker { IsDropDownOpen = true }),
        ("Calendar", () => new Calendar()),
        ("Calendar.Year", () => new Calendar { DisplayMode = CalendarMode.Year }),
        ("Calendar.Decade", () => new Calendar { DisplayMode = CalendarMode.Decade }),
        ("DatePicker", () => new DatePicker()),
        ("TimePicker", () => new TimePicker()),
        ("TimePicker.24Hour.Seconds", () => new TimePicker { ClockIdentifier = "24HourClock", UseSeconds = true }),
        ("DatePickerPresenter", () => new DatePickerPresenter()),
        ("TimePickerPresenter", () => new TimePickerPresenter()),
        ("NumericUpDown", () => new NumericUpDown()),
        ("TreeView", () => new TreeView { ItemsSource = new[] { new TreeViewItem { Header = "Parent", ItemsSource = new[] { "Child" } } } }),
        ("DrawerPage", () => new DrawerPage()),
        ("CommandBar", () => new CommandBar()),
        ("PipsPager", () => new PipsPager { NumberOfPages = 5, SelectedPageIndex = 1 }),
    ];

    private static MaterialCalendar OpenedCalendar(Action<MaterialCalendar> open, MaterialCalendarLayout layout = MaterialCalendarLayout.Modal)
    {
        var calendar = new MaterialCalendar { Layout = layout };
        open(calendar);
        return calendar;
    }

    private static readonly ThemeVariant[] Variants =
    [
        ThemeVariant.Dark,
        ThemeVariant.Light,
        MaterialTheme.DarkHighContrast,
        MaterialTheme.LightHighContrast,
    ];

    public class When_The_Theme_Is_Applied : MaterialThemeTests
    {
        [AvaloniaTest]
        public void It_renders_every_themed_control_without_errors()
        {
            var failures = new List<string>();

            foreach (var variant in Variants)
            {
                foreach (var (name, factory) in Controls)
                {
                    using var sink = CapturingLogSink.Install();
                    Window? window = null;

                    try
                    {
                        window = new Window { RequestedThemeVariant = variant, Content = factory(), SizeToContent = SizeToContent.WidthAndHeight };
                        window.Show();
                    }
                    catch (Exception ex)
                    {
                        failures.Add($"{name} ({variant}): threw {ex.GetType().Name}: {ex.Message}");
                    }
                    finally
                    {
                        window?.Close();
                    }

                    failures.AddRange(sink.Entries.Select(entry => $"{name} ({variant}): {entry}"));
                }
            }

            Assert.That(failures, Is.Empty, "Themed controls produced errors:" + Environment.NewLine + string.Join(Environment.NewLine, failures));
        }
    }

    public class When_GetDensityStyle_Is_Called : MaterialThemeTests
    {
        [AvaloniaTest]
        public void It_returns_the_theme_density()
        {
            var app = Application.Current!;
            try
            {
                app.Styles.OfType<MaterialTheme>().First().DensityStyle = DensityStyle.Compact;

                Assert.That(MaterialTheme.GetDensityStyle(app), Is.EqualTo(DensityStyle.Compact));
            }
            finally
            {
                MaterialTheme.SetDensityStyle(app, DensityStyle.Normal);
            }
        }

        [AvaloniaTest]
        public void It_returns_normal_without_a_theme() =>
            Assert.That(MaterialTheme.GetDensityStyle(new Application()), Is.EqualTo(DensityStyle.Normal));
    }

    public class When_SetDensityStyle_Is_Called : MaterialThemeTests
    {
        [AvaloniaTest]
        public void It_applies_the_compact_dimensions()
        {
            var app = Application.Current!;
            try
            {
                MaterialTheme.SetDensityStyle(app, DensityStyle.Compact);

                Assert.Multiple(() =>
                {
                    Assert.That(app.Styles.OfType<MaterialTheme>().First().DensityStyle, Is.EqualTo(DensityStyle.Compact));
                    Assert.That(app.TryGetResource("ButtonMinHeight", null, out var height), Is.True);
                    Assert.That(height, Is.EqualTo(36d));
                });
            }
            finally
            {
                MaterialTheme.SetDensityStyle(app, DensityStyle.Normal);
            }
        }

        [AvaloniaTest]
        public void It_does_nothing_without_a_theme() =>
            Assert.DoesNotThrow(() => MaterialTheme.SetDensityStyle(new Application(), DensityStyle.Compact));
    }
}
