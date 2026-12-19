using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;

namespace CCSWE.Avalonia.Material;

internal enum PickerModeTogglePlacement
{
    Header,
    Actions,
}

/// <summary>
/// The M3 picker dialog chrome shared by the date, time and range dialogs: title, headline, a mode toggle in the
/// header (date) or the action row (time), the content, and Cancel/OK. With the <c>FullScreen</c> class a top bar
/// with Close and Save replaces the action row. OK and Save raise <see cref="DialogHost"/>'s confirm event, Cancel
/// and Close its cancel event.
/// </summary>
[TemplatePart(ActionsTogglePart, typeof(ContentPresenter))]
[TemplatePart(CancelButtonPart, typeof(Button))]
[TemplatePart(CloseButtonPart, typeof(Button))]
[TemplatePart(ConfirmButtonPart, typeof(Button))]
[TemplatePart(HeaderTogglePart, typeof(ContentPresenter))]
[TemplatePart(SaveButtonPart, typeof(Button))]
[PseudoClasses(ToggleInActionsPseudoClass)]
internal sealed class PickerDialogSurface : ContentControl
{
    public const string ActionsTogglePart = "PART_ActionsToggle";
    public const string CancelButtonPart = "PART_CancelButton";
    public const string CloseButtonPart = "PART_CloseButton";
    public const string ConfirmButtonPart = "PART_ConfirmButton";
    public const string HeaderTogglePart = "PART_HeaderToggle";
    public const string SaveButtonPart = "PART_SaveButton";
    public const string ToggleInActionsPseudoClass = ":toggle-in-actions";

    public static readonly StyledProperty<string?> CancelTextProperty =
        AvaloniaProperty.Register<PickerDialogSurface, string?>(nameof(CancelText));

    public static readonly StyledProperty<string?> ConfirmTextProperty =
        AvaloniaProperty.Register<PickerDialogSurface, string?>(nameof(ConfirmText));

    public static readonly StyledProperty<object?> HeadlineProperty =
        AvaloniaProperty.Register<PickerDialogSurface, object?>(nameof(Headline));

    public static readonly StyledProperty<bool> IsConfirmEnabledProperty =
        AvaloniaProperty.Register<PickerDialogSurface, bool>(nameof(IsConfirmEnabled), true);

    public static readonly StyledProperty<object?> ModeToggleProperty =
        AvaloniaProperty.Register<PickerDialogSurface, object?>(nameof(ModeToggle));

    public static readonly StyledProperty<PickerModeTogglePlacement> ModeTogglePlacementProperty =
        AvaloniaProperty.Register<PickerDialogSurface, PickerModeTogglePlacement>(nameof(ModeTogglePlacement));

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<PickerDialogSurface, string?>(nameof(Title));

    private ContentPresenter? _actionsToggle;
    private Button? _cancelButton;
    private Button? _closeButton;
    private Button? _confirmButton;
    private ContentPresenter? _headerToggle;
    private Button? _saveButton;

    static PickerDialogSurface()
    {
        TitleProperty.Changed.AddClassHandler<PickerDialogSurface>((surface, e) =>
            AutomationProperties.SetName(surface, e.GetNewValue<string?>()));
        ModeTogglePlacementProperty.Changed.AddClassHandler<PickerDialogSurface>((surface, _) =>
            surface.UpdateModeToggle());
        ModeToggleProperty.Changed.AddClassHandler<PickerDialogSurface>((surface, e) =>
        {
            surface.UpdateLogicalChild(e);
            surface.UpdateModeToggle();
        });
        HeadlineProperty.Changed.AddClassHandler<PickerDialogSurface>((surface, e) => surface.UpdateLogicalChild(e));
    }

    public string? CancelText
    {
        get => GetValue(CancelTextProperty);
        set => SetValue(CancelTextProperty, value);
    }

    public string? ConfirmText
    {
        get => GetValue(ConfirmTextProperty);
        set => SetValue(ConfirmTextProperty, value);
    }

    public object? Headline
    {
        get => GetValue(HeadlineProperty);
        set => SetValue(HeadlineProperty, value);
    }

    /// <summary>Whether OK is enabled; false while the content's input is invalid.</summary>
    public bool IsConfirmEnabled
    {
        get => GetValue(IsConfirmEnabledProperty);
        set => SetValue(IsConfirmEnabledProperty, value);
    }

    public object? ModeToggle
    {
        get => GetValue(ModeToggleProperty);
        set => SetValue(ModeToggleProperty, value);
    }

    public PickerModeTogglePlacement ModeTogglePlacement
    {
        get => GetValue(ModeTogglePlacementProperty);
        set => SetValue(ModeTogglePlacementProperty, value);
    }

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _cancelButton?.Click -= OnCancelClick;
        _closeButton?.Click -= OnCancelClick;
        _confirmButton?.Click -= OnConfirmClick;
        _saveButton?.Click -= OnConfirmClick;

        _cancelButton = e.NameScope.Find<Button>(CancelButtonPart);
        _closeButton = e.NameScope.Find<Button>(CloseButtonPart);
        _confirmButton = e.NameScope.Find<Button>(ConfirmButtonPart);
        _saveButton = e.NameScope.Find<Button>(SaveButtonPart);
        _headerToggle = e.NameScope.Find<ContentPresenter>(HeaderTogglePart);
        _actionsToggle = e.NameScope.Find<ContentPresenter>(ActionsTogglePart);

        _cancelButton?.Click += OnCancelClick;
        _closeButton?.Click += OnCancelClick;
        _confirmButton?.Click += OnConfirmClick;
        _saveButton?.Click += OnConfirmClick;

        UpdateModeToggle();
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e) =>
        RaiseEvent(new RoutedEventArgs(DialogHost.CancelRequestedEvent));

    private void OnConfirmClick(object? sender, RoutedEventArgs e)
    {
        if (IsConfirmEnabled)
        {
            RaiseEvent(new RoutedEventArgs(DialogHost.ConfirmRequestedEvent));
        }
    }

    // Controls set as the headline or mode toggle are logical children, as Content is, so they get their templated
    // parent, styles and resources from the surface's owner.
    private void UpdateLogicalChild(AvaloniaPropertyChangedEventArgs e)
    {
        if (e.OldValue is ILogical old)
        {
            LogicalChildren.Remove(old);
        }

        if (e.NewValue is ILogical child && child.LogicalParent is null)
        {
            LogicalChildren.Add(child);
        }
    }

    // One control can't sit in two presenters: empty the one losing it before filling the other.
    private void UpdateModeToggle()
    {
        var inActions = ModeTogglePlacement == PickerModeTogglePlacement.Actions;
        PseudoClasses.Set(ToggleInActionsPseudoClass, inActions);

        var (from, to) = inActions ? (_headerToggle, _actionsToggle) : (_actionsToggle, _headerToggle);
        from?.Content = null;
        to?.Content = ModeToggle;
    }
}
