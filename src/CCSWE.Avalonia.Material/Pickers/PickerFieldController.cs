using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// The open and close behavior a picker field owns (a public field can't derive from an internal base): one picker at
/// a time, the field's open state kept in step, the picker cancelled when the field closes it, the result applied on
/// OK, and focus back on the field afterwards when it was there on opening. The dialog host handles the field leaving
/// the visual tree.
/// </summary>
internal sealed class PickerFieldController<T> where T : struct
{
    private readonly Action<T> _apply;
    private CancellationTokenSource? _cancellation;
    private readonly Control _field;
    private readonly Func<IInputElement?> _focusTarget;
    private readonly Action<bool> _setOpen;
    private readonly Func<CancellationToken, Task<T?>> _show;

    /// <param name="field">The field.</param>
    /// <param name="show">Shows the picker and returns its result, or null when cancelled.</param>
    /// <param name="apply">Applies a confirmed result.</param>
    /// <param name="setOpen">Sets the field's open state.</param>
    /// <param name="focusTarget">Takes focus when the picker closes, if the field had it on opening.</param>
    public PickerFieldController(Control field, Func<CancellationToken, Task<T?>> show, Action<T> apply, Action<bool> setOpen,
        Func<IInputElement?> focusTarget)
    {
        _field = field;
        _show = show;
        _apply = apply;
        _setOpen = setOpen;
        _focusTarget = focusTarget;
    }

    public bool IsOpen => _cancellation is not null;

    /// <summary>Cancels the open picker.</summary>
    public void Close() => _cancellation?.Cancel();

    /// <summary>Shows the picker unless it's open.</summary>
    public async void Open()
    {
        if (_cancellation is not null || TopLevel.GetTopLevel(_field) is null)
        {
            return;
        }

        var restoreFocus = _field.IsKeyboardFocusWithin;
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        _setOpen(true);
        try
        {
            if (await _show(cancellation.Token) is { } result)
            {
                _apply(result);
            }
        }
        finally
        {
            _cancellation = null;
            _setOpen(false);
            if (restoreFocus && TopLevel.GetTopLevel(_field) is not null)
            {
                _focusTarget()?.Focus();
            }
        }
    }

    /// <summary>
    /// Shows the picker from the field's button. Pressing the button focuses the text box around it, which would get
    /// focus back, and on a touch device the soft keyboard, when the picker closes; the button clears focus first.
    /// </summary>
    public void OpenFromButton()
    {
        if (_cancellation is null)
        {
            TopLevel.GetTopLevel(_field)?.FocusManager?.Focus(null);
        }

        Open();
    }
}
