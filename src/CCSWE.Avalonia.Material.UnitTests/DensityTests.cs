using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class DensityTests
{
    private static readonly Regex CompactKey = new(@"x:Key=""(\w+)Compact""", RegexOptions.Compiled);

    private static MaterialTheme Theme => Application.Current!.Styles.OfType<MaterialTheme>().First();

    // Lay a control out in a window under the given density and return its rendered height.
    // No explicit InvalidateMeasure: this asserts the resource change auto-invalidates layout,
    // exactly as the runtime DensityStyle toggle relies on. Density is reset afterwards so the
    // shared application state does not leak between tests.
    private static double HeightUnder(Control control, DensityStyle density)
    {
        try
        {
            Theme.DensityStyle = DensityStyle.Normal;

            // Host in a StackPanel so the control takes its desired height instead of
            // stretching to fill the window.
            var window = new Window { Content = new StackPanel { Children = { control } } };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            Theme.DensityStyle = density;
            Dispatcher.UIThread.RunJobs();

            return control.Bounds.Height;
        }
        finally
        {
            Theme.DensityStyle = DensityStyle.Normal;
        }
    }

    private static Button Filled(bool enabled = true)
    {
        var button = new Button { Content = "x", IsEnabled = enabled };
        button.Classes.Add("Filled");
        return button;
    }

    // Lay out a single ListBoxItem inside a classed nav ListBox and return the item height.
    private static double NavItemHeightUnder(string listClass, DensityStyle density)
    {
        try
        {
            Theme.DensityStyle = DensityStyle.Normal;

            var item = new ListBoxItem { Content = "x" };
            var list = new ListBox();
            list.Classes.Add(listClass);
            list.Items.Add(item);

            var window = new Window { Content = list };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            Theme.DensityStyle = density;
            Dispatcher.UIThread.RunJobs();

            return item.Bounds.Height;
        }
        finally
        {
            Theme.DensityStyle = DensityStyle.Normal;
        }
    }

    public class When_DensityStyle_Is_Normal : DensityTests
    {
        [AvaloniaTest]
        public void It_keeps_the_text_field_at_56() =>
            Assert.That(HeightUnder(new TextBox(), DensityStyle.Normal), Is.EqualTo(56));

        [AvaloniaTest]
        public void It_keeps_the_button_at_40() =>
            Assert.That(HeightUnder(new Button { Content = "x" }, DensityStyle.Normal), Is.EqualTo(40));

        [AvaloniaTest]
        public void It_keeps_the_numeric_stepper_at_56() =>
            Assert.That(HeightUnder(new NumericUpDown(), DensityStyle.Normal), Is.EqualTo(56));

        [AvaloniaTest]
        public void It_keeps_the_fab_at_56() =>
            Assert.That(HeightUnder(new MaterialFloatingActionButton(), DensityStyle.Normal), Is.EqualTo(56));

        [AvaloniaTest]
        public void It_keeps_the_nav_drawer_item_at_56() =>
            Assert.That(NavItemHeightUnder("NavigationDrawer", DensityStyle.Normal), Is.EqualTo(56));

        [AvaloniaTest]
        public void It_keeps_the_nav_rail_item_at_56() =>
            Assert.That(NavItemHeightUnder("NavigationRail", DensityStyle.Normal), Is.EqualTo(56));

        [AvaloniaTest]
        public void It_keeps_the_command_bar_at_48() =>
            Assert.That(HeightUnder(new CommandBar(), DensityStyle.Normal), Is.EqualTo(48));

        [AvaloniaTest]
        public void It_keeps_the_date_picker_at_56() =>
            Assert.That(HeightUnder(new DatePicker(), DensityStyle.Normal), Is.EqualTo(56));

        [AvaloniaTest]
        public void It_keeps_the_time_picker_at_56() =>
            Assert.That(HeightUnder(new TimePicker(), DensityStyle.Normal), Is.EqualTo(56));
    }

    public class When_DensityStyle_Is_Compact : DensityTests
    {
        [AvaloniaTest]
        public void It_shrinks_the_text_field_to_48() =>
            Assert.That(HeightUnder(new TextBox(), DensityStyle.Compact), Is.EqualTo(48));

        [AvaloniaTest]
        public void It_shrinks_the_button_to_36() =>
            Assert.That(HeightUnder(new Button { Content = "x" }, DensityStyle.Compact), Is.EqualTo(36));

        [AvaloniaTest]
        public void It_shrinks_a_filled_class_button_to_36() =>
            Assert.That(HeightUnder(Filled(), DensityStyle.Compact), Is.EqualTo(36));

        [AvaloniaTest]
        public void It_shrinks_a_disabled_filled_class_button_to_36() =>
            Assert.That(HeightUnder(Filled(enabled: false), DensityStyle.Compact), Is.EqualTo(36));

        [AvaloniaTest]
        public void It_shrinks_the_numeric_stepper_to_48() =>
            Assert.That(HeightUnder(new NumericUpDown(), DensityStyle.Compact), Is.EqualTo(48));

        [AvaloniaTest]
        public void It_shrinks_the_fab_to_48() =>
            Assert.That(HeightUnder(new MaterialFloatingActionButton(), DensityStyle.Compact), Is.EqualTo(48));

        [AvaloniaTest]
        public void It_shrinks_the_nav_drawer_item_to_48() =>
            Assert.That(NavItemHeightUnder("NavigationDrawer", DensityStyle.Compact), Is.EqualTo(48));

        [AvaloniaTest]
        public void It_shrinks_the_nav_rail_item_to_48() =>
            Assert.That(NavItemHeightUnder("NavigationRail", DensityStyle.Compact), Is.EqualTo(48));

        [AvaloniaTest]
        public void It_shrinks_the_command_bar_to_40() =>
            Assert.That(HeightUnder(new CommandBar(), DensityStyle.Compact), Is.EqualTo(40));

        [AvaloniaTest]
        public void It_shrinks_the_date_picker_to_48() =>
            Assert.That(HeightUnder(new DatePicker(), DensityStyle.Compact), Is.EqualTo(48));

        [AvaloniaTest]
        public void It_shrinks_the_time_picker_to_48() =>
            Assert.That(HeightUnder(new TimePicker(), DensityStyle.Compact), Is.EqualTo(48));
    }

    public class When_Compact_Class_Is_Applied : DensityTests
    {
        // The per-control .Compact class shrinks the control even while the theme stays Normal.
        [AvaloniaTest]
        public void It_shrinks_only_the_classed_text_field()
        {
            var classed = new TextBox();
            classed.Classes.Add("Compact");

            Assert.That(HeightUnder(classed, DensityStyle.Normal), Is.EqualTo(48));
            Assert.That(HeightUnder(new TextBox(), DensityStyle.Normal), Is.EqualTo(56));
        }
    }

    public class When_Compact_Keys_Are_Defined : DensityTests
    {
        // Dimensions.axaml's *Compact keys feed the per-control .Compact class; DensityStyles/Compact.axaml
        // overrides the base keys for theme-level Compact. The two must agree.
        [AvaloniaTest]
        public void It_matches_each_compact_class_value_to_the_theme_level_compact_value()
        {
            var keys = CompactKey.Matches(EmbeddedXaml.Read("Dimensions.axaml")).Select(match => match.Groups[1].Value).ToList();
            var mismatches = new List<string>();

            try
            {
                foreach (var key in keys)
                {
                    Theme.DensityStyle = DensityStyle.Normal;
                    ((IResourceNode)Theme).TryGetResource($"{key}Compact", null, out var classValue);

                    Theme.DensityStyle = DensityStyle.Compact;
                    ((IResourceNode)Theme).TryGetResource(key, null, out var densityValue);

                    if (!Equals(classValue, densityValue))
                    {
                        mismatches.Add($"{key}Compact = {classValue}, {key} (Compact) = {densityValue}");
                    }
                }
            }
            finally
            {
                Theme.DensityStyle = DensityStyle.Normal;
            }

            Assert.That(keys, Is.Not.Empty);
            Assert.That(mismatches, Is.Empty, string.Join(Environment.NewLine, mismatches));
        }
    }
}
