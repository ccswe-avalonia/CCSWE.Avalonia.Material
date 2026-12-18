using System;
using System.Diagnostics.CodeAnalysis;
using CultureInfo = System.Globalization.CultureInfo;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.VisualTree;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class DateTimePickerTests
{
    private static Window Show(Control content)
    {
        var window = new Window { Content = content, Width = 600, Height = 600 };
        window.Show();
        return window;
    }

    private static T Part<T>(Visual root, string name) where T : Control =>
        root.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);

    public class When_A_Wheel_Picker_Popup_Is_Shown : DateTimePickerTests
    {
        [AvaloniaTest]
        [TestCase(typeof(DatePickerPresenter))]
        [TestCase(typeof(TimePickerPresenter))]
        public void It_shows_ok_and_cancel_text_buttons(Type presenterType)
        {
            var presenter = (TemplatedControl)Activator.CreateInstance(presenterType)!;
            Show(presenter);

            var accept = Part<Button>(presenter, "PART_AcceptButton");
            var dismiss = Part<Button>(presenter, "PART_DismissButton");

            Assert.Multiple(() =>
            {
                Assert.That(accept.Content, Is.EqualTo("OK"));
                Assert.That(dismiss.Content, Is.EqualTo("Cancel"));
                Assert.That(accept.Classes, Does.Contain("Text"));
                Assert.That(dismiss.Classes, Does.Contain("Text"));
            });
        }
    }

    public class When_A_Calendar_Is_Shown : DateTimePickerTests
    {
        [AvaloniaTest]
        public void It_labels_weekdays_with_one_letter()
        {
            var culture = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

            try
            {
                var calendar = new Calendar { FirstDayOfWeek = DayOfWeek.Sunday };
                Show(calendar);

                var monthView = Part<Grid>(calendar, "PART_MonthView");
                var titles = monthView.Children.Where(c => Grid.GetRow(c) == 0)
                    .OrderBy(Grid.GetColumn)
                    .Select(c => c.GetVisualDescendants().OfType<TextBlock>().Single().Text);

                Assert.That(titles, Is.EqualTo(new[] { "S", "M", "T", "W", "T", "F", "S" }));
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }
    }

    public class When_A_Calendar_Date_Picker_Is_Shown : DateTimePickerTests
    {
        [AvaloniaTest]
        public void It_highlights_today()
        {
            var picker = new CalendarDatePicker();
            Show(picker);

            Assert.That(picker.IsTodayHighlighted, Is.True);
        }

        [AvaloniaTest]
        public void It_opens_the_calendar_when_the_icon_button_is_clicked()
        {
            var picker = new CalendarDatePicker { Width = 220, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            var window = Show(picker);

            var button = Part<Button>(picker, "PART_Button");
            var center = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window)!.Value;
            window.MouseDown(center, MouseButton.Left);
            window.MouseUp(center, MouseButton.Left);

            Assert.That(picker.IsDropDownOpen, Is.True);
        }
    }
}
