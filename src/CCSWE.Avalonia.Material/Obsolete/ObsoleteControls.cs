using System;
using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

// The obsolete pre-12.5 names. Each styles as its replacement (StyleKeyOverride), so the replacement's
// themes and styles, including an app's, apply to it.

internal static class ObsoleteDiagnostics
{
    public const string Renamed = "CCSWEAM0001";
}

/// <summary>Obsolete name for <see cref="MaterialBadge"/>.</summary>
[Obsolete("Use MaterialBadge. Removed when the library moves to Avalonia 13.", DiagnosticId = ObsoleteDiagnostics.Renamed)]
[PublicAPI]
public class Badge : MaterialBadge
{
    protected override Type StyleKeyOverride => typeof(MaterialBadge);
}

/// <summary>Obsolete name for <see cref="MaterialBadgedPanel"/>.</summary>
[Obsolete("Use MaterialBadgedPanel. Removed when the library moves to Avalonia 13.", DiagnosticId = ObsoleteDiagnostics.Renamed)]
[PublicAPI]
public class BadgedPanel : MaterialBadgedPanel
{
    protected override Type StyleKeyOverride => typeof(MaterialBadgedPanel);
}

/// <summary>Obsolete name for <see cref="MaterialCard"/>.</summary>
[Obsolete("Use MaterialCard. Removed when the library moves to Avalonia 13.", DiagnosticId = ObsoleteDiagnostics.Renamed)]
[PublicAPI]
public class Card : MaterialCard
{
    protected override Type StyleKeyOverride => typeof(MaterialCard);
}

/// <summary>Obsolete name for <see cref="MaterialCircularProgressIndicator"/>.</summary>
[Obsolete("Use MaterialCircularProgressIndicator. Removed when the library moves to Avalonia 13.", DiagnosticId = ObsoleteDiagnostics.Renamed)]
[PublicAPI]
public class CircularProgressIndicator : MaterialCircularProgressIndicator
{
    protected override Type StyleKeyOverride => typeof(MaterialCircularProgressIndicator);
}

/// <summary>Obsolete name for <see cref="MaterialDivider"/>.</summary>
[Obsolete("Use MaterialDivider. Removed when the library moves to Avalonia 13.", DiagnosticId = ObsoleteDiagnostics.Renamed)]
[PublicAPI]
public class Divider : MaterialDivider
{
    protected override Type StyleKeyOverride => typeof(MaterialDivider);
}

/// <summary>Obsolete name for <see cref="MaterialFloatingActionButton"/>.</summary>
[Obsolete("Use MaterialFloatingActionButton. Removed when the library moves to Avalonia 13.", DiagnosticId = ObsoleteDiagnostics.Renamed)]
[PublicAPI]
public class FloatingActionButton : MaterialFloatingActionButton
{
    protected override Type StyleKeyOverride => typeof(MaterialFloatingActionButton);
}
