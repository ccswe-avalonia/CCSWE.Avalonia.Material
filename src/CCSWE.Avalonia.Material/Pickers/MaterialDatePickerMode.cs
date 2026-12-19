using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

/// <summary>How <see cref="MaterialDatePicker"/> shows its picker.</summary>
[PublicAPI]
public enum MaterialDatePickerMode
{
    /// <summary>A dialog over the app, with a scrim.</summary>
    Modal,

    /// <summary>A calendar below the field. Shows the modal dialog in this release.</summary>
    Docked,
}
