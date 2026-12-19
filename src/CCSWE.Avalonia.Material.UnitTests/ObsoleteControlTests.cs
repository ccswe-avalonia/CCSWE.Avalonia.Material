using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Styling;
using Avalonia.VisualTree;
using NUnit.Framework;

namespace CCSWE.Avalonia.Material.UnitTests;

#pragma warning disable CCSWEAM0001

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class ObsoleteControlTests
{
    private static readonly (Func<Control> Obsolete, Func<Control> Replacement)[] TemplatedControls =
    [
        (() => new Badge { Content = "1" }, () => new MaterialBadge { Content = "1" }),
        (() => new Card { Content = "Card" }, () => new MaterialCard { Content = "Card" }),
        (() => new CircularProgressIndicator { Value = 60 }, () => new MaterialCircularProgressIndicator { Value = 60 }),
        (() => new Divider { Header = "Header" }, () => new MaterialDivider { Header = "Header" }),
        (() => new FloatingActionButton { Content = "+" }, () => new MaterialFloatingActionButton { Content = "+" }),
    ];

    private static T Render<T>(T control, Action<Window>? configure = null) where T : Control
    {
        var window = new Window { Content = control, SizeToContent = SizeToContent.WidthAndHeight };
        configure?.Invoke(window);
        window.Show();
        return control;
    }

    private static string[] TemplateParts(Control control) =>
        control.GetVisualDescendants().Select(v => $"{v.GetType().Name}#{(v as Control)?.Name}").ToArray();

    public class When_An_Obsolete_Control_Is_Shown : ObsoleteControlTests
    {
        [AvaloniaTest]
        public void It_applies_the_replacement_template()
        {
            foreach (var (obsolete, replacement) in TemplatedControls)
            {
                var sut = Render(obsolete());
                var expected = Render(replacement());

                Assert.That(TemplateParts(sut), Is.Not.Empty, sut.GetType().Name);
                Assert.That(TemplateParts(sut), Is.EqualTo(TemplateParts(expected)), sut.GetType().Name);
            }
        }

        [AvaloniaTest]
        [TestCase("Filled", "M3FilledCard")]
        [TestCase("Outlined", "M3OutlinedCard")]
        public void It_applies_the_card_variant_theme(string variant, string themeKey)
        {
            var sut = new Card();
            sut.Classes.Add(variant);

            Render(sut);

            Assert.That(sut.TryFindResource(themeKey, out var expected), Is.True);
            Assert.That(sut.Theme, Is.SameAs(expected));
        }

        [AvaloniaTest]
        public void It_matches_a_style_for_its_replacement()
        {
            var sut = Render(new Card(), window => window.Styles.Add(new Style(x => x.OfType<MaterialCard>())
            {
                Setters = { new Setter(global::Avalonia.Visual.OpacityProperty, 0.5) },
            }));

            Assert.That(sut.Opacity, Is.EqualTo(0.5));
        }

        [AvaloniaTest]
        public void It_uses_an_app_theme_for_its_replacement()
        {
            var appTheme = new ControlTheme(typeof(MaterialCard))
            {
                Setters = { new Setter(global::Avalonia.Visual.OpacityProperty, 0.5) },
            };

            var sut = new Card();
            var window = new Window { Resources = { [typeof(MaterialCard)] = appTheme } };
            window.Content = sut;
            window.Show();

            Assert.That(sut.Opacity, Is.EqualTo(0.5));
        }
    }
}
