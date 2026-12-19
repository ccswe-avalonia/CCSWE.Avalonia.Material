using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

/// <summary>How the modal date picker takes a date.</summary>
[PublicAPI]
public enum MaterialDateInputMode
{
    /// <summary>A calendar to pick a day from.</summary>
    Calendar,

    /// <summary>A text field to type the date into.</summary>
    Input,
}
