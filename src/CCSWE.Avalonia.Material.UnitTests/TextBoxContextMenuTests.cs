using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class TextBoxContextMenuTests
{
    private static MenuItem[] Open(TextBox textBox)
    {
        var flyout = (MenuFlyout)textBox.ContextFlyout!;
        flyout.ShowAt(textBox);
        Dispatcher.UIThread.RunJobs();
        return flyout.Items.OfType<MenuItem>().ToArray();
    }

    private static T Show<T>(T control) where T : Control
    {
        new Window { Content = control }.Show();
        Dispatcher.UIThread.RunJobs();
        return control;
    }

    [AvaloniaTest]
    public void It_enables_cut_and_copy_only_with_a_selection()
    {
        var textBox = Show(new TextBox { Text = "Some text" });

        var items = Open(textBox);
        Assert.That(items.Select(i => i.Header), Is.EqualTo(new[] { "Cut", "Copy", "Paste", "Select all" }));
        Assert.That(items.Take(2).Select(i => i.IsEffectivelyEnabled), Is.All.False);

        textBox.SelectAll();
        Dispatcher.UIThread.RunJobs();

        Assert.That(items.Take(2).Select(i => i.IsEffectivelyEnabled), Is.All.True);
    }

    [AvaloniaTest]
    public void It_selects_all_the_text()
    {
        var textBox = Show(new TextBox { Text = "Some text" });

        Open(textBox)[3].Command!.Execute(null);

        Assert.That(textBox.SelectedText, Is.EqualTo("Some text"));
    }

    [AvaloniaTest]
    public void It_is_on_the_filled_field_and_the_number_field()
    {
        var filled = Show(new TextBox { Classes = { "Filled" } });
        var number = Show(new NumericUpDown()).GetVisualDescendants().OfType<TextBox>().Single();

        Assert.That(new[] { filled.ContextFlyout, number.ContextFlyout }, Is.All.InstanceOf<MenuFlyout>());
    }
}
