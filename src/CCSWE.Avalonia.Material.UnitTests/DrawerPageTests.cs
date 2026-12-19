using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.NUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class DrawerPageTests
{
    private static Border Container(ToggleButton toggle) =>
        toggle.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_Container");

    private static T Show<T>(T content) where T : Control
    {
        var window = new Window { Width = 400, Height = 600, Content = content };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return content;
    }

    private static T TemplatePart<T>(Control control, string name) where T : Control =>
        control.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);

    public class When_The_Drawer_Is_A_Flyout : DrawerPageTests
    {
        [AvaloniaTest]
        [TestCase(false)]
        [TestCase(true)]
        public void It_draws_the_pane_button_as_an_icon_button(bool isOpen)
        {
            var page = Show(new DrawerPage { DrawerBehavior = DrawerBehavior.Flyout, IsOpen = isOpen });
            var toggle = TemplatePart<ToggleButton>(page, "PART_PaneButton");

            Assert.Multiple(() =>
            {
                Assert.That(toggle.Bounds.Size, Is.EqualTo(new Size(40, 40)));
                Assert.That(toggle.IsChecked, Is.EqualTo(isOpen));
                Assert.That(Container(toggle).BorderThickness, Is.EqualTo(default(Thickness)));
                Assert.That(((ISolidColorBrush)Container(toggle).Background!).Color, Is.EqualTo(Colors.Transparent));
            });
        }
    }

    public class When_The_Drawer_Is_Compact : DrawerPageTests
    {
        [AvaloniaTest]
        public void It_centers_the_compact_toggle_over_the_rail()
        {
            var page = Show(new DrawerPage { DrawerLayoutBehavior = DrawerLayoutBehavior.CompactOverlay, CompactDrawerLength = 80 });
            var toggle = TemplatePart<ToggleButton>(page, "PART_CompactPaneToggle");
            var center = toggle.TranslatePoint(new Point(toggle.Bounds.Width / 2, 0), page)!.Value;

            Assert.Multiple(() =>
            {
                Assert.That(toggle.IsVisible, Is.True);
                Assert.That(toggle.Bounds.Size, Is.EqualTo(new Size(40, 40)));
                Assert.That(center.X, Is.EqualTo(40));
            });
        }
    }

    public class When_The_Drawer_Is_Not_Compact : DrawerPageTests
    {
        [AvaloniaTest]
        public void It_hides_the_compact_toggle_slot()
        {
            var page = Show(new DrawerPage { DrawerPlacement = DrawerPlacement.Top, CompactDrawerLength = 80 });

            Assert.That(TemplatePart<Panel>(page, "PART_CompactPaneSlot").IsVisible, Is.False);
        }
    }

    public class When_A_ListBox_Hosts_Navigation : DrawerPageTests
    {
        [AvaloniaTest]
        [TestCase("NavigationDrawer")]
        [TestCase("NavigationRail")]
        public void It_stacks_destinations_without_virtualizing(string hostClass)
        {
            var list = Show(new ListBox { Classes = { hostClass }, Items = { new ListBoxItem(), new ListBoxItem() } });

            Assert.That(list.ItemsPanelRoot, Is.TypeOf<StackPanel>());
        }
    }
}
