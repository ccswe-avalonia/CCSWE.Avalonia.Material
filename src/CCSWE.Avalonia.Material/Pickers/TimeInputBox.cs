using System.Buffers;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.TextInput;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// The hour or minute field of <see cref="TimeInputFields"/>: at most two digits. A digit typed into a full field
/// replaces the digit after the caret, or starts the field over at its end (Compose's two-digit overwrite); other
/// typed text never lands. <see cref="TimeInputFields"/> checks every change, pasted text included.
/// </summary>
internal sealed class TimeInputBox : TextBox
{
    private static readonly SearchValues<char> Digits = SearchValues.Create("0123456789");

    public TimeInputBox()
    {
        MaxLength = 2;
        TextInputOptions.SetContentType(this, TextInputContentType.Digits);
    }

    /// <summary>Whether text was typed since the owner last cleared this; other edits (delete, cut, paste) leave it false.</summary>
    public bool WasTyped { get; set; }

    // Focus that doesn't come from a pointer (the dialog's first focus, a mode switch) selects the text, so a typed digit
    // replaces it.
    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);

        if (e.NavigationMethod != NavigationMethod.Pointer)
        {
            SelectAll();
        }
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        if (e.Text is not { Length: > 0 } text || text.AsSpan().ContainsAnyExcept(Digits))
        {
            e.Handled = true;
            return;
        }

        if (Text is { Length: 2 } current && SelectionStart == SelectionEnd && text.Length == 1)
        {
            var caret = CaretIndex;
            e.Handled = true;
            var next = caret switch
            {
                0 => string.Concat(text, current.AsSpan(1)),
                1 => string.Concat(current.AsSpan(0, 1), text),
                _ => text,
            };

            // Text that doesn't change raises no TextChanged, which would leave WasTyped set for the next edit.
            WasTyped = next != current;
            Text = next;
            CaretIndex = caret < 2 ? caret + 1 : 1;
            return;
        }

        WasTyped = true;
        base.OnTextInput(e);
    }
}
