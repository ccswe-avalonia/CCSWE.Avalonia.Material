using Avalonia.Controls;
using Avalonia.Interactivity;

namespace CCSWE.Avalonia.Material.Demo.Views.Pages;

public partial class DateTimePage : GalleryPage
{
    private static readonly Func<DateOnly, bool> Weekdays = date => date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);

    private DateOnly? _dialogDate;
    private MaterialDateRange? _dialogRange;
    private TimeOnly? _dialogTime;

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

    private void OnOpenRangeDialogClick(object? sender, RoutedEventArgs e) => ShowRangeDialog((Control)sender!, MaterialDateInputMode.Calendar);

    private void OnOpenRangeInputDialogClick(object? sender, RoutedEventArgs e) => ShowRangeDialog((Control)sender!, MaterialDateInputMode.Input);

    private void OnOpenTimeDialogClick(object? sender, RoutedEventArgs e) => ShowTimeDialog((Control)sender!, MaterialTimeInputMode.Dial);

    private void OnOpenTimeTextDialogClick(object? sender, RoutedEventArgs e) => ShowTimeDialog((Control)sender!, MaterialTimeInputMode.Text);

    private void OnRangePickerSelectedRangeChanged(object? sender, RoutedEventArgs e)
    {
        var picker = sender as MaterialDateRangePicker;
        RangeResult.Text = $"Selected: {picker?.SelectedStartDate?.ToString("D") ?? "none"} to {picker?.SelectedEndDate?.ToString("D") ?? "none"}";
    }

    private void OnTimePickerSelectedTimeChanged(object? sender, RoutedEventArgs e) =>
        TimeResult.Text = (sender as MaterialTimePicker)?.SelectedTime is { } time ? $"Selected: {time:t}" : "Selected: none";

    private async void ShowDialog(Control owner, MaterialDateInputMode mode)
    {
        var result = await MaterialDatePickerDialog.ShowAsync(owner, new MaterialDatePickerOptions { SelectedDate = _dialogDate, InputMode = mode });
        if (result is { } date)
        {
            _dialogDate = date;
        }

        DateResult.Text = result is null ? "Dialog: cancelled" : $"Dialog: {result:D}";
    }

    private async void ShowRangeDialog(Control owner, MaterialDateInputMode mode)
    {
        var result = await MaterialDateRangePickerDialog.ShowAsync(owner, new MaterialDateRangePickerOptions
        {
            SelectedStartDate = _dialogRange?.Start,
            SelectedEndDate = _dialogRange?.End,
            InputMode = mode,
        });
        if (result is { } range)
        {
            _dialogRange = range;
        }

        RangeResult.Text = result is { } value ? $"Dialog: {value.Start:D} to {value.End:D}" : "Dialog: cancelled";
    }

    private async void ShowTimeDialog(Control owner, MaterialTimeInputMode mode)
    {
        var result = await MaterialTimePickerDialog.ShowAsync(owner, new MaterialTimePickerOptions { SelectedTime = _dialogTime, InputMode = mode });
        if (result is { } time)
        {
            _dialogTime = time;
        }

        TimeResult.Text = result is null ? "Dialog: cancelled" : $"Dialog: {result:t}";
    }
}
