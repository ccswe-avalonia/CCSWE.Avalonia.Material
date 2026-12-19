using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// Switches between two children with Compose's <c>DatePickerDisplayModeAnimation</c>: the second slides up from its
/// own height and fades in while the first fades out and moves up by <see cref="ParallaxOffset"/>; switching back
/// reverses it. The height follows from one child's to the other's, clipped. At rest only the active child is
/// visible, so focus can't reach the other.
/// </summary>
internal sealed class ModeSwitchPanel : Panel
{
    public static readonly StyledProperty<TimeSpan> DurationProperty =
        AvaloniaProperty.Register<ModeSwitchPanel, TimeSpan>(nameof(Duration));

    public static readonly StyledProperty<Easing> EasingProperty =
        AvaloniaProperty.Register<ModeSwitchPanel, Easing>(nameof(Easing), new LinearEasing());

    public static readonly StyledProperty<bool> IsSecondActiveProperty =
        AvaloniaProperty.Register<ModeSwitchPanel, bool>(nameof(IsSecondActive));

    public static readonly StyledProperty<double> ParallaxOffsetProperty =
        AvaloniaProperty.Register<ModeSwitchPanel, double>(nameof(ParallaxOffset), 48);

    /// <summary>0 shows the first child, 1 the second; animated between them.</summary>
    internal static readonly StyledProperty<double> ProgressProperty =
        AvaloniaProperty.Register<ModeSwitchPanel, double>(nameof(Progress));

    private DoubleTransition? _transition;
    private Transitions? _transitions;
    private bool _attached;

    static ModeSwitchPanel()
    {
        ClipToBoundsProperty.OverrideDefaultValue<ModeSwitchPanel>(true);
        AffectsMeasure<ModeSwitchPanel>(ProgressProperty);
    }

    public TimeSpan Duration
    {
        get => GetValue(DurationProperty);
        set => SetValue(DurationProperty, value);
    }

    public Easing Easing
    {
        get => GetValue(EasingProperty);
        set => SetValue(EasingProperty, value);
    }

    public bool IsSecondActive
    {
        get => GetValue(IsSecondActiveProperty);
        set => SetValue(IsSecondActiveProperty, value);
    }

    public double ParallaxOffset
    {
        get => GetValue(ParallaxOffsetProperty);
        set => SetValue(ParallaxOffsetProperty, value);
    }

    internal double Progress
    {
        get => GetValue(ProgressProperty);
        private set => SetValue(ProgressProperty, value);
    }

    private Control? First => Children.Count > 0 ? Children[0] : null;

    private Control? Second => Children.Count > 1 ? Children[1] : null;

    protected override Size ArrangeOverride(Size finalSize)
    {
        var progress = Progress;
        if (First is { } first)
        {
            first.Arrange(new Rect(0, -ParallaxOffset * progress, finalSize.Width, first.DesiredSize.Height));
            first.Opacity = 1 - progress;
        }

        if (Second is { } second)
        {
            var height = second.DesiredSize.Height;
            second.Arrange(new Rect(0, height * (1 - progress), finalSize.Width, height));
            second.Opacity = progress;
        }

        return finalSize;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        Size first = default, second = default;
        if (First is { IsVisible: true } a)
        {
            a.Measure(availableSize);
            first = a.DesiredSize;
        }

        if (Second is { IsVisible: true } b)
        {
            b.Measure(availableSize);
            second = b.DesiredSize;
        }

        // At rest only one child is visible; while switching, the height moves from one to the other.
        var progress = Progress;
        var height = First?.IsVisible != true ? second.Height
            : Second?.IsVisible != true ? first.Height
            : first.Height + (second.Height - first.Height) * progress;
        return new Size(Math.Max(first.Width, second.Width), height);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;
        SetProgress(animate: false);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _attached = false;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsSecondActiveProperty)
        {
            SetProgress(animate: _attached);
        }
        else if (change.Property == ProgressProperty)
        {
            UpdateVisibility();
        }
    }

    protected override void ChildrenChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        base.ChildrenChanged(sender, e);
        UpdateVisibility();
    }

    private void SetProgress(bool animate)
    {
        var target = IsSecondActive ? 1d : 0d;
        if (!animate || Duration <= TimeSpan.Zero)
        {
            Transitions = null;
            Progress = target;
            return;
        }

        // Both children show while switching. The transition stays in place, so a switch back mid-way runs from the
        // current progress.
        First?.IsVisible = true;
        Second?.IsVisible = true;
        _transition ??= new DoubleTransition { Property = ProgressProperty };
        _transition.Duration = Duration;
        _transition.Easing = Easing;
        if (Transitions != _transitions)
        {
            _transitions ??= [_transition];
            Transitions = _transitions;
        }

        Progress = target;
    }

    private void UpdateVisibility()
    {
        var progress = Progress;
        var target = IsSecondActive ? 1d : 0d;
        if (progress != target)
        {
            return;
        }

        First?.IsVisible = !IsSecondActive;
        Second?.IsVisible = IsSecondActive;
    }
}
