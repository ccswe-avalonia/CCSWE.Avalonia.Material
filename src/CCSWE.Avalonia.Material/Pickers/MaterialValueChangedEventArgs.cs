using Avalonia.Interactivity;
using JetBrains.Annotations;

namespace CCSWE.Avalonia.Material;

/// <summary>Arguments for a picker's value change: the value before and after.</summary>
/// <typeparam name="T">The value's type, such as <see cref="DateOnly"/>? or <see cref="TimeOnly"/>?.</typeparam>
[PublicAPI]
public class MaterialValueChangedEventArgs<T>(RoutedEvent routedEvent, T oldValue, T newValue) : RoutedEventArgs(routedEvent)
{
    /// <summary>The value after the change.</summary>
    public T NewValue { get; } = newValue;

    /// <summary>The value before the change.</summary>
    public T OldValue { get; } = oldValue;
}
