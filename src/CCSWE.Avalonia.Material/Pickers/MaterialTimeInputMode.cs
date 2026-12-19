using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

/// <summary>The mode the time picker opens in.</summary>
[PublicAPI]
public enum MaterialTimeInputMode
{
    /// <summary>The clock dial.</summary>
    Dial,

    /// <summary>Hour and minute text fields.</summary>
    Text,
}
