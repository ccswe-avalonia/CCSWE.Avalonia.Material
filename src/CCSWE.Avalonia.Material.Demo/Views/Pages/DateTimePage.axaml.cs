using Avalonia.Controls;
using Avalonia.Interactivity;

namespace CCSWE.Avalonia.Material.Demo.Views.Pages;

public partial class DateTimePage : GalleryPage
{
    private static readonly Func<DateOnly, bool> Weekdays = date => date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);

    private DateOnly? _dialogDate;

    public DateTimePage()
    {
        InitializeComponent();

        var today = DateOnly.FromDateTime(DateTime.Today);
        var first = new DateOnly(today.Year, today.Month, 1);
        var last = first.AddMonths(2).AddDays(-1);
        ConstrainedCalendar.MinDate = first;
        ConstrainedCalendar.MaxDate = last;
        ConstrainedCalendar.IsDateSelectable = Weekdays;
        ConstrainedDatePicker.MinDate = first;
        ConstrainedDatePicker.MaxDate = last;
        ConstrainedDatePicker.IsDateSelectable = Weekdays;
    }

    private static string Selected(DateOnly? date) => date is { } value ? $"Selected: {value:D}" : "Selected: none";

    private void OnCalendarSelectedDateChanged(object? sender, RoutedEventArgs e) =>
        CalendarResult.Text = Selected((sender as MaterialCalendar)?.SelectedDate);

    private void OnDatePickerSelectedDateChanged(object? sender, RoutedEventArgs e) =>
        DateResult.Text = Selected((sender as MaterialDatePicker)?.SelectedDate);

    private void OnOpenDialogClick(object? sender, RoutedEventArgs e) => ShowDialog((Control)sender!, MaterialDateInputMode.Calendar);

    private void OnOpenInputDialogClick(object? sender, RoutedEventArgs e) => ShowDialog((Control)sender!, MaterialDateInputMode.Input);

    private async void ShowDialog(Control owner, MaterialDateInputMode mode)
    {
        var result = await MaterialDatePickerDialog.ShowAsync(owner, new MaterialDatePickerOptions { SelectedDate = _dialogDate, InputMode = mode });
        if (result is { } date)
        {
            _dialogDate = date;
        }

        DateResult.Text = result is null ? "Dialog: cancelled" : $"Dialog: {result:D}";
    }
}
