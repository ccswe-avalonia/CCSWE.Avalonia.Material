using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

/// <summary>How <see cref="MaterialDatePicker"/> shows its picker.</summary>
[PublicAPI]
public enum MaterialDatePickerMode
{
    /// <summary>A dialog over the app, with a scrim.</summary>
    Modal,

    /// <summary>The docked calendar, with Cancel and OK, in a popup below the field.</summary>
    Docked,
}
