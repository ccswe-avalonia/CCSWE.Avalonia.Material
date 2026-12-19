using System.Runtime.CompilerServices;
using Avalonia.Controls;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// On Android, Back arrives as an Escape first and <see cref="TopLevel.BackRequestedEvent"/> follows; a keyboard's Esc
/// arrives alone, with the same key. A layer that closes on that Escape records it, and a BackRequested this soon after
/// is consumed, so one Back closes one layer. Used by <see cref="DialogHost"/> and the docked picker fields.
/// </summary>
internal static class BackAfterEscape
{
    private const long WindowMilliseconds = 1000;

    private static readonly ConditionalWeakTable<TopLevel, StrongBox<long>> EscapeTimes = new();

    /// <summary>Platform seam for tests.</summary>
    internal static Func<bool> IsAndroid { get; set; } = OperatingSystem.IsAndroid;

    /// <summary>Records an Escape that closed a layer in <paramref name="topLevel"/>.</summary>
    public static void Record(TopLevel topLevel)
    {
        if (IsAndroid())
        {
            EscapeTimes.AddOrUpdate(topLevel, new StrongBox<long>(Environment.TickCount64));
        }
    }

    /// <summary>Returns whether a BackRequested follows a recorded Escape, and forgets the Escape.</summary>
    public static bool TryConsume(TopLevel topLevel)
    {
        if (!EscapeTimes.TryGetValue(topLevel, out var escapeAt))
        {
            return false;
        }

        EscapeTimes.Remove(topLevel);
        return Environment.TickCount64 - escapeAt.Value <= WindowMilliseconds;
    }
}
