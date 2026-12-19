using System.Diagnostics.CodeAnalysis;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.NUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class PickerDialogSurfaceTests
{
    private static T Part<T>(Control root, string name) where T : Control =>
        root.GetVisualDescendants().OfType<T>().First(c => c.Name == name);

    private static PickerDialogSurface Show(PickerDialogSurface surface)
    {
        var window = new Window { Width = 600, Height = 800, Content = surface };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return surface;
    }

    public class When_Placing_The_Mode_Toggle : PickerDialogSurfaceTests
    {
        [AvaloniaTest]
        [TestCase(false, "PART_HeaderToggle")]
        [TestCase(true, "PART_ActionsToggle")]
        public void It_shows_the_toggle_in_one_place(bool inActions, string expected)
        {
            var toggle = new Button { Content = "Toggle" };
            Show(new PickerDialogSurface
            {
                ModeToggle = toggle,
                ModeTogglePlacement = inActions ? PickerModeTogglePlacement.Actions : PickerModeTogglePlacement.Header,
            });

            Assert.That(toggle.GetVisualAncestors().OfType<ContentPresenter>().First().Name, Is.EqualTo(expected));
        }

        [AvaloniaTest]
        public void It_moves_the_toggle_both_ways()
        {
            var toggle = new Button { Content = "Toggle" };
            var surface = Show(new PickerDialogSurface { ModeToggle = toggle });

            surface.ModeTogglePlacement = PickerModeTogglePlacement.Actions;
            Dispatcher.UIThread.RunJobs();
            var inActions = toggle.GetVisualAncestors().OfType<ContentPresenter>().First().Name;
            surface.ModeTogglePlacement = PickerModeTogglePlacement.Header;
            Dispatcher.UIThread.RunJobs();

            Assert.That((inActions, toggle.GetVisualAncestors().OfType<ContentPresenter>().First().Name),
                Is.EqualTo(("PART_ActionsToggle", "PART_HeaderToggle")));
        }
    }

    public class When_Confirming : PickerDialogSurfaceTests
    {
        [AvaloniaTest]
        public void It_labels_the_actions_from_the_strings()
        {
            var surface = Show(new PickerDialogSurface());

            Assert.That(
                (Part<Button>(surface, PickerDialogSurface.ConfirmButtonPart).Content, Part<Button>(surface, PickerDialogSurface.CancelButtonPart).Content),
                Is.EqualTo(((object)"OK", (object)"Cancel")));
        }

        [AvaloniaTest]
        public void It_disables_OK_while_confirm_is_disabled()
        {
            var surface = Show(new PickerDialogSurface { IsConfirmEnabled = false });
            var raised = false;
            surface.AddHandler(DialogHost.ConfirmRequestedEvent, (_, _) => raised = true);
            var confirm = Part<Button>(surface, PickerDialogSurface.ConfirmButtonPart);

            confirm.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            Assert.That((confirm.IsEnabled, raised), Is.EqualTo((false, false)));
        }
    }

    public class When_Full_Screen : PickerDialogSurfaceTests
    {
        [AvaloniaTest]
        public void It_shows_the_top_bar_instead_of_the_actions()
        {
            var surface = Show(new PickerDialogSurface { Classes = { "FullScreen" } });

            Assert.Multiple(() =>
            {
                Assert.That(Part<Grid>(surface, "PART_TopBar").IsVisible, Is.True);
                Assert.That(Part<Grid>(surface, "PART_Actions").IsVisible, Is.False);
                Assert.That(Part<Button>(surface, PickerDialogSurface.SaveButtonPart).Content, Is.EqualTo("Save"));
                Assert.That(AutomationProperties.GetName(Part<Button>(surface, PickerDialogSurface.CloseButtonPart)), Is.EqualTo("Close"));
            });
        }

        [AvaloniaTest]
        public void It_puts_the_header_left_of_the_content_below_the_top_bar_in_landscape()
        {
            var surface = Show(new PickerDialogSurface { Classes = { "FullScreen", "Landscape" }, Title = "Select dates", Content = new Border { Height = 200 } });
            var header = Part<StackPanel>(surface, "PART_Header");
            var content = surface.Presenter!;
            var topBar = Part<Grid>(surface, "PART_TopBar");

            Assert.Multiple(() =>
            {
                Assert.That(content.Bounds.Left, Is.EqualTo(header.Bounds.Right));
                Assert.That(content.Bounds.Top, Is.EqualTo(header.Bounds.Top));
                Assert.That(header.Bounds.Top, Is.EqualTo(topBar.Bounds.Bottom));
                Assert.That(Part<MaterialDivider>(surface, "PART_Divider").IsVisible, Is.False);
            });
        }

        [AvaloniaTest]
        public void It_confirms_on_Save_while_enabled_and_cancels_on_Close()
        {
            var surface = Show(new PickerDialogSurface { Classes = { "FullScreen" }, IsConfirmEnabled = false });
            int confirmed = 0, cancelled = 0;
            surface.AddHandler(DialogHost.ConfirmRequestedEvent, (_, _) => confirmed++);
            surface.AddHandler(DialogHost.CancelRequestedEvent, (_, _) => cancelled++);
            var save = Part<Button>(surface, PickerDialogSurface.SaveButtonPart);

            save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var disabled = (save.IsEnabled, confirmed);
            surface.IsConfirmEnabled = true;
            save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Part<Button>(surface, PickerDialogSurface.CloseButtonPart).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            Assert.That((disabled, confirmed, cancelled), Is.EqualTo(((false, 0), 1, 1)));
        }
    }

    public class When_Read_By_Assistive_Technology : PickerDialogSurfaceTests
    {
        [AvaloniaTest]
        public void It_presents_the_host_as_a_window_named_by_the_title()
        {
            var owner = new Button { Content = "Open" };
            var window = new Window { Width = 600, Height = 800, Content = owner };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            DialogHost.ShowAsync<DateOnly>(owner, new PickerDialogSurface { Title = "Select date" }, () => null);
            Dispatcher.UIThread.RunJobs();
            var peer = ControlAutomationPeer.CreatePeerForElement(window.GetVisualDescendants().OfType<DialogHost>().Single());

            Assert.That((peer.GetAutomationControlType(), peer.GetName()), Is.EqualTo((AutomationControlType.Window, "Select date")));
        }
    }
}
