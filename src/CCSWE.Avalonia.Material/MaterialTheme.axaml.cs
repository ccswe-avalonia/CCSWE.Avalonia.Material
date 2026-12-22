using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// The CCSWE Material 3 theme for Avalonia. It supplies the whole control surface itself
/// (no base theme such as Fluent or Simple is required). Add it once to
/// <see cref="global::Avalonia.Application.Styles"/>:
/// <code>
/// &lt;Application xmlns:theme="using:CCSWE.Avalonia.Material"&gt;
///   &lt;Application.Styles&gt;
///     &lt;theme:MaterialTheme /&gt;
///   &lt;/Application.Styles&gt;
/// &lt;/Application&gt;
/// </code>
/// Select a variant via <c>RequestedThemeVariant</c>: <see cref="ThemeVariant.Dark"/>,
/// <see cref="ThemeVariant.Light"/>, <see cref="DarkHighContrast"/> or <see cref="LightHighContrast"/>.
/// Set <see cref="DensityStyle"/> to <see cref="Material.DensityStyle.Compact"/> for a
/// denser, desktop-oriented layout; at runtime, <see cref="SetDensityStyle"/> changes it app-wide.
/// </summary>
public class MaterialTheme : Styles, IResourceNode
{
    /// <summary>
    /// The dark high-contrast variant. Inherits <see cref="ThemeVariant.Dark"/>; in XAML use
    /// <c>{x:Static theme:MaterialTheme.DarkHighContrast}</c>.
    /// </summary>
    [PublicAPI]
    public static readonly ThemeVariant DarkHighContrast = new(nameof(DarkHighContrast), ThemeVariant.Dark);

    public static readonly DirectProperty<MaterialTheme, DensityStyle> DensityStyleProperty =
        AvaloniaProperty.RegisterDirect<MaterialTheme, DensityStyle>(
            nameof(DensityStyle), o => o.DensityStyle, (o, v) => o.DensityStyle = v);

    /// <summary>
    /// The light high-contrast variant. Inherits <see cref="ThemeVariant.Light"/>; in XAML use
    /// <c>{x:Static theme:MaterialTheme.LightHighContrast}</c>.
    /// </summary>
    [PublicAPI]
    public static readonly ThemeVariant LightHighContrast = new(nameof(LightHighContrast), ThemeVariant.Light);

    private readonly ResourceDictionary _compactStyles;
    private DensityStyle _densityStyle;

    public MaterialTheme(IServiceProvider? serviceProvider = null)
    {
        AvaloniaXamlLoader.Load(serviceProvider, this);

        _compactStyles = (ResourceDictionary)GetAndRemove("CompactStyles");

        object GetAndRemove(string key)
        {
            var value = Resources[key]
                        ?? throw new KeyNotFoundException($"Key {key} was not found in the resources");
            Resources.Remove(key);
            return value;
        }
    }

    /// <summary>
    /// Gets or sets the layout density of the theme. Defaults to
    /// <see cref="Material.DensityStyle.Normal"/>.
    /// </summary>
    [PublicAPI]
    public DensityStyle DensityStyle
    {
        get => _densityStyle;
        set => SetAndRaise(DensityStyleProperty, ref _densityStyle, value);
    }

    /// <summary>
    /// Gets the layout density of the first <see cref="MaterialTheme"/> in the application's styles,
    /// or <see cref="Material.DensityStyle.Normal"/> when there is none.
    /// </summary>
    /// <param name="application">The application whose styles hold the theme.</param>
    [PublicAPI]
    public static DensityStyle GetDensityStyle(Application application)
    {
        ArgumentNullException.ThrowIfNull(application);

        foreach (var theme in application.Styles.OfType<MaterialTheme>())
        {
            return theme.DensityStyle;
        }

        return DensityStyle.Normal;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == DensityStyleProperty)
        {
            Owner?.NotifyHostedResourcesChanged(ResourcesChangedEventArgs.Create());
        }
    }

    /// <summary>
    /// Sets the layout density of every <see cref="MaterialTheme"/> in the application's styles. Controls
    /// re-resolve their dimensions at once; nothing happens when the application has no theme.
    /// </summary>
    /// <param name="application">The application whose styles hold the theme.</param>
    /// <param name="density">The density to apply.</param>
    [PublicAPI]
    public static void SetDensityStyle(Application application, DensityStyle density)
    {
        ArgumentNullException.ThrowIfNull(application);

        foreach (var theme in application.Styles.OfType<MaterialTheme>())
        {
            theme.DensityStyle = density;
        }
    }

    bool IResourceNode.TryGetResource(object key, ThemeVariant? theme, out object? value)
    {
        // Compact overrides shadow the base dimension keys; check them first.
        if (_densityStyle == DensityStyle.Compact
            && _compactStyles.TryGetResource(key, theme, out value))
        {
            return true;
        }

        return base.TryGetResource(key, theme, out value);
    }
}
