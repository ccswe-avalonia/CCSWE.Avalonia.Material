using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Avalonia.Styling;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// Implicit control themes for the obsolete control names. A control finds its implicit theme by its exact
/// <c>StyleKey</c>, so each old name gets a theme based on its replacement's. Built in code: XAML that
/// names an obsolete type fails the build (AVLN5001).
/// </summary>
internal static class ObsoleteControlThemes
{
    public const string DiagnosticId = "CCSWEAM0001";

#pragma warning disable CCSWEAM0001
    private static readonly Dictionary<Type, Type> Replacements = new()
    {
        [typeof(Badge)] = typeof(MaterialBadge),
        [typeof(BadgedPanel)] = typeof(MaterialBadgedPanel),
        [typeof(Card)] = typeof(MaterialCard),
        [typeof(CircularProgressIndicator)] = typeof(MaterialCircularProgressIndicator),
        [typeof(Divider)] = typeof(MaterialDivider),
        [typeof(FloatingActionButton)] = typeof(MaterialFloatingActionButton),
    };
#pragma warning restore CCSWEAM0001

    /// <summary>
    /// Returns a theme for <paramref name="key"/> when it is an obsolete control type, based on the theme
    /// <paramref name="findTheme"/> returns for its replacement. Themes are cached in <paramref name="cache"/>.
    /// </summary>
    public static bool TryGet(object key, Dictionary<Type, ControlTheme> cache, Func<Type, ControlTheme?> findTheme,
        [NotNullWhen(true)] out ControlTheme? theme)
    {
        theme = null;

        if (key is not Type type || !Replacements.TryGetValue(type, out var replacement))
        {
            return false;
        }

        if (cache.TryGetValue(type, out theme))
        {
            return true;
        }

        if (findTheme(replacement) is not { } basedOn)
        {
            return false;
        }

        theme = new ControlTheme(type) { BasedOn = basedOn };
        cache[type] = theme;
        return true;
    }
}
