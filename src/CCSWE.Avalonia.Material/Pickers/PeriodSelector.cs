using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Layout;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// The time picker's AM/PM selector (Compose <c>PeriodToggle</c>): two toggle buttons in an outlined container, stacked
/// beside the time in portrait and side by side in landscape. Exactly one is checked.
/// </summary>
[TemplatePart(AmPart, typeof(ToggleButton))]
[TemplatePart(PmPart, typeof(ToggleButton))]
internal sealed class PeriodSelector : TemplatedControl
{
    public const string AmPart = "PART_Am";
    public const string PmPart = "PART_Pm";

    public static readonly StyledProperty<bool> IsPmProperty =
        AvaloniaProperty.Register<PeriodSelector, bool>(nameof(IsPm), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<PeriodSelector, Orientation>(nameof(Orientation), Orientation.Vertical);

    private ToggleButton? _am;
    private ToggleButton? _pm;

    public bool IsPm
    {
        get => GetValue(IsPmProperty);
        set => SetValue(IsPmProperty, value);
    }

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    private void OnAmClick(object? sender, RoutedEventArgs e)
    {
        IsPm = false;
        UpdateButtons();
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _am?.Click -= OnAmClick;
        _pm?.Click -= OnPmClick;

        _am = e.NameScope.Find<ToggleButton>(AmPart);
        _pm = e.NameScope.Find<ToggleButton>(PmPart);

        _am?.Click += OnAmClick;
        _pm?.Click += OnPmClick;
        UpdateButtons();
    }

    private void OnPmClick(object? sender, RoutedEventArgs e)
    {
        IsPm = true;
        UpdateButtons();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsPmProperty)
        {
            UpdateButtons();
        }
    }

    // A click on the checked button unchecks it; put both back.
    private void UpdateButtons()
    {
        _am?.IsChecked = !IsPm;
        _pm?.IsChecked = IsPm;
    }

}
