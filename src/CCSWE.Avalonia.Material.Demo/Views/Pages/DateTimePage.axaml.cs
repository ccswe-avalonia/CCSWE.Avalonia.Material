using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;

namespace CCSWE.Avalonia.Material.Demo.Views.Pages;

public partial class DateTimePage : GalleryPage
{
    private static readonly DateOnly Sample = new(2026, 12, 18);

    public DateTimePage()
    {
        InitializeComponent();

        var today = DateOnly.FromDateTime(DateTime.Today);
        var first = new DateOnly(today.Year, today.Month, 1);
        ConstrainedCalendar.MinDate = first;
        ConstrainedCalendar.MaxDate = first.AddMonths(2).AddDays(-1);
        ConstrainedCalendar.IsDateSelectable = date => date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
    }

    private void OnCalendarSelectedDateChanged(object? sender, RoutedEventArgs e) =>
        CalendarResult.Text = sender is MaterialCalendar { SelectedDate: { } date }
            ? $"Selected: {date:D}"
            : "Selected: none";

    // Temporary dialog host samples; task 4a replaces them with the date picker dialog.
    private static Button ModeToggle(string icon, string name)
    {
        var path = new PathIcon();
        var toggle = new Button { Content = path };
        toggle.Bind(ThemeProperty, toggle.GetResourceObservable("M3IconButton"));
        path.Bind(PathIcon.DataProperty, path.GetResourceObservable(icon));
        AutomationProperties.SetName(toggle, name);
        return toggle;
    }

    private async void Show(Control owner, PickerDialogSurface surface)
    {
        var result = await DialogHost.ShowAsync<DateOnly>(owner, surface, () => Sample);
        DialogResult.Text = $"Result: {result?.ToString() ?? "cancelled"}";
    }

    private void OnActionsToggleClick(object? sender, RoutedEventArgs e) =>
        Show((Control)sender!, new PickerDialogSurface
        {
            Title = "Select time",
            ModeToggle = ModeToggle("Material_IconKeyboard", "Switch to text input"),
            ModeTogglePlacement = PickerModeTogglePlacement.Actions,
            Content = new TextBlock { Text = "Time picker content", Margin = new(24), Width = 280 },
        });

    private void OnHeaderToggleClick(object? sender, RoutedEventArgs e) =>
        Show((Control)sender!, new PickerDialogSurface
        {
            Title = "Select date",
            Headline = "Dec 18, 2026",
            ModeToggle = ModeToggle("Material_IconEdit", "Switch to text input"),
            Content = new TextBox { PlaceholderText = "Date", Margin = new(24, 16), Width = 312 },
        });

    private void OnPopupsClick(object? sender, RoutedEventArgs e)
    {
        var comboBox = new ComboBox { ItemsSource = new[] { "One", "Two", "Three" }, SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch };
        ToolTip.SetTip(comboBox, "A tooltip inside the dialog");
        Show((Control)sender!, new PickerDialogSurface
        {
            Title = "Popups",
            Headline = "ComboBox",
            Content = new StackPanel { Margin = new(24, 16), Width = 312, Children = { comboBox } },
        });
    }
}
