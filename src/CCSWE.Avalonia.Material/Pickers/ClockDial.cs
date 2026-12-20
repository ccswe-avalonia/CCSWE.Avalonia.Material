using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Metadata;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace CCSWE.Avalonia.Material;

/// <summary>
/// The time picker's clock dial (Compose <c>ClockFace</c>): the hour or minute numbers on a circular face, with a
/// handle on the selected value. The 24-hour hour dial adds an inner ring for 12–23. A press or drag picks a value
/// (minutes snap to 5 on a tap and to 1 on a drag); arrows step it, PageUp/PageDown step minutes by 5, and Enter on the
/// hour dial, like releasing the pointer, raises <see cref="HourPicked"/>.
/// </summary>
[PseudoClasses(MinutesPseudoClass)]
internal sealed class ClockDial : Control
{
    // Compose's inner ring radius on its 256 dial; the dial scales it with its size.
    private const double InnerRingRatio = 69.0 / 256;

    public const string MinutesPseudoClass = ":minutes";

    // Compose's outer ring radius on its 256 dial.
    private const double OuterRingRatio = 101.0 / 256;

    public static readonly StyledProperty<double> CenterSizeProperty =
        AvaloniaProperty.Register<ClockDial, double>(nameof(CenterSize), 8);

    public static readonly StyledProperty<IBrush?> FaceBrushProperty =
        AvaloniaProperty.Register<ClockDial, IBrush?>(nameof(FaceBrush));

    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<ClockDial>();

    public static readonly StyledProperty<IBrush?> HandleBrushProperty =
        AvaloniaProperty.Register<ClockDial, IBrush?>(nameof(HandleBrush));

    public static readonly StyledProperty<IBrush?> HandleForegroundProperty =
        AvaloniaProperty.Register<ClockDial, IBrush?>(nameof(HandleForeground));

    public static readonly StyledProperty<double> HandleSizeProperty =
        AvaloniaProperty.Register<ClockDial, double>(nameof(HandleSize), 48);

    public static readonly RoutedEvent<RoutedEventArgs> HourPickedEvent =
        RoutedEvent.Register<ClockDial, RoutedEventArgs>(nameof(HourPicked), RoutingStrategies.Bubble);

    public static readonly StyledProperty<bool> IsMinuteDialProperty =
        AvaloniaProperty.Register<ClockDial, bool>(nameof(IsMinuteDial));

    public static readonly StyledProperty<double> LabelFontSizeProperty =
        AvaloniaProperty.Register<ClockDial, double>(nameof(LabelFontSize), 16);

    public static readonly DirectProperty<ClockDial, TimeModel> TimeProperty =
        AvaloniaProperty.RegisterDirect<ClockDial, TimeModel>(nameof(Time), o => o.Time, (o, v) => o.Time = v);

    public static readonly StyledProperty<double> TrackWidthProperty =
        AvaloniaProperty.Register<ClockDial, double>(nameof(TrackWidth), 2);

    private bool _pressed;
    private TimeModel _time = new(0, 0, false);

    static ClockDial()
    {
        AffectsRender<ClockDial>(CenterSizeProperty, FaceBrushProperty, ForegroundProperty, HandleBrushProperty, HandleForegroundProperty,
            HandleSizeProperty, IsMinuteDialProperty, LabelFontSizeProperty, TimeProperty, TrackWidthProperty);
        FocusableProperty.OverrideDefaultValue<ClockDial>(true);
    }

    /// <summary>Raised when an hour is picked: the pointer released on the hour dial, or Enter.</summary>
    public event EventHandler<RoutedEventArgs>? HourPicked
    {
        add => AddHandler(HourPickedEvent, value);
        remove => RemoveHandler(HourPickedEvent, value);
    }

    public double CenterSize
    {
        get => GetValue(CenterSizeProperty);
        set => SetValue(CenterSizeProperty, value);
    }

    public IBrush? FaceBrush
    {
        get => GetValue(FaceBrushProperty);
        set => SetValue(FaceBrushProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public IBrush? HandleBrush
    {
        get => GetValue(HandleBrushProperty);
        set => SetValue(HandleBrushProperty, value);
    }

    /// <summary>The selected number, redrawn over the handle.</summary>
    public IBrush? HandleForeground
    {
        get => GetValue(HandleForegroundProperty);
        set => SetValue(HandleForegroundProperty, value);
    }

    public double HandleSize
    {
        get => GetValue(HandleSizeProperty);
        set => SetValue(HandleSizeProperty, value);
    }

    public bool IsMinuteDial
    {
        get => GetValue(IsMinuteDialProperty);
        set => SetValue(IsMinuteDialProperty, value);
    }

    public double LabelFontSize
    {
        get => GetValue(LabelFontSizeProperty);
        set => SetValue(LabelFontSizeProperty, value);
    }

    internal (int Minimum, int Maximum) Range => IsMinuteDial ? (0, 59) : Time.Is24Hour ? (0, 23) : (1, 12);

    public TimeModel Time
    {
        get => _time;
        set => SetAndRaise(TimeProperty, ref _time, value);
    }

    public double TrackWidth
    {
        get => GetValue(TrackWidthProperty);
        set => SetValue(TrackWidthProperty, value);
    }

    /// <summary>The value the dial shows and steps: the hour as displayed, or the minute.</summary>
    internal int Value => IsMinuteDial ? Time.Minute : Time.DisplayHour;

    private void DrawLabel(DrawingContext context, string text, Point at, IBrush brush)
    {
        var typeface = new Typeface(TextElement.GetFontFamily(this));
        var formatted = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, LabelFontSize, brush);
        context.DrawText(formatted, new Point(at.X - formatted.Width / 2, at.Y - formatted.Height / 2));
    }

    private void DrawLabels(DrawingContext context, Point center, double size, IBrush? brush)
    {
        if (brush is null)
        {
            return;
        }

        var outer = IsMinuteDial ? TimeModel.Minutes : Time.Is24Hour ? TimeModel.OuterHours : TimeModel.Hours;
        for (var i = 0; i < outer.Length; i++)
        {
            DrawLabel(context, Label(outer[i], IsMinuteDial, innerRing: false), PointAt(center, i * Math.Tau / 12, size * OuterRingRatio), brush);
        }

        if (!IsMinuteDial && Time.Is24Hour)
        {
            var inner = TimeModel.InnerHours;
            for (var i = 0; i < inner.Length; i++)
            {
                DrawLabel(context, Label(inner[i], minute: false, innerRing: true), PointAt(center, i * Math.Tau / 12, size * InnerRingRatio), brush);
            }
        }
    }

    private Point HandleCenter(Point center, double size)
    {
        if (IsMinuteDial)
        {
            return PointAt(center, Time.MinuteAngle, size * OuterRingRatio);
        }

        return PointAt(center, Time.HourAngle, size * (Time.IsHourOnInnerRing ? InnerRingRatio : OuterRingRatio));
    }

    private static string Label(int value, bool minute, bool innerRing) =>
        minute || (value == 0 && !innerRing) ? value.ToString("00", CultureInfo.CurrentCulture) : value.ToString(CultureInfo.CurrentCulture);

    protected override AutomationPeer OnCreateAutomationPeer() => new ClockDialAutomationPeer(this);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.KeyModifiers != KeyModifiers.None)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Up or Key.Right:
                Step(1);
                break;
            case Key.Down or Key.Left:
                Step(-1);
                break;
            case Key.PageUp when IsMinuteDial:
                Step(5);
                break;
            case Key.PageDown when IsMinuteDial:
                Step(-5);
                break;
            case Key.Enter when !IsMinuteDial:
                RaiseEvent(new RoutedEventArgs(HourPickedEvent));
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _pressed = false;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_pressed)
        {
            Pick(e.GetPosition(this), tap: false);
            e.Handled = true;
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        // A touch drag would otherwise become a scroll of the dialog and take the pointer from the dial.
        e.PreventGestureRecognition();

        _pressed = true;
        e.Pointer.Capture(this);
        Focus(NavigationMethod.Pointer);
        Pick(e.GetPosition(this), tap: true);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_pressed)
        {
            return;
        }

        _pressed = false;
        e.Pointer.Capture(null);
        e.Handled = true;
        if (!IsMinuteDial)
        {
            RaiseEvent(new RoutedEventArgs(HourPickedEvent));
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsMinuteDialProperty)
        {
            PseudoClasses.Set(MinutesPseudoClass, IsMinuteDial);
        }

        if (change.Property == IsMinuteDialProperty || change.Property == TimeProperty)
        {
            if (ControlAutomationPeer.FromElement(this) is ClockDialAutomationPeer peer)
            {
                peer.RaiseValueChanged();
            }
        }
    }

    private void Pick(Point position, bool tap)
    {
        var size = Math.Min(Bounds.Width, Bounds.Height);
        var dx = position.X - Bounds.Width / 2;
        var dy = position.Y - Bounds.Height / 2;
        Time = IsMinuteDial
            ? Time.WithMinuteAt(dx, dy, tap)
            : Time.WithHourAt(dx, dy, size * (InnerRingRatio + OuterRingRatio) / 2);
    }

    private static Point PointAt(Point center, double angle, double radius) =>
        new(center.X + Math.Sin(angle) * radius, center.Y - Math.Cos(angle) * radius);

    public override void Render(DrawingContext context)
    {
        var size = Math.Min(Bounds.Width, Bounds.Height);
        if (size <= 0)
        {
            return;
        }

        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
        context.DrawEllipse(FaceBrush, null, center, size / 2, size / 2);

        var handle = HandleCenter(center, size);
        var handleRadius = HandleSize / 2;
        if (HandleBrush is { } handleBrush)
        {
            context.DrawLine(new Pen(handleBrush, TrackWidth), center, handle);
            context.DrawEllipse(handleBrush, null, center, CenterSize / 2, CenterSize / 2);
            context.DrawEllipse(handleBrush, null, handle, handleRadius, handleRadius);
        }

        DrawLabels(context, center, size, Foreground);

        // The numbers under the handle, in the handle's foreground.
        using (context.PushGeometryClip(new EllipseGeometry(new Rect(handle.X - handleRadius, handle.Y - handleRadius, HandleSize, HandleSize))))
        {
            DrawLabels(context, center, size, HandleForeground);
        }
    }

    internal void SetDisplayedValue(int value)
    {
        var (minimum, maximum) = Range;
        value = Math.Clamp(value, minimum, maximum);
        Time = IsMinuteDial ? Time with { Minute = value } : Time.StepHour(value - Time.DisplayHour);
    }

    private void Step(int delta) => Time = IsMinuteDial ? Time.StepMinute(delta) : Time.StepHour(delta);

    private sealed class ClockDialAutomationPeer(ClockDial owner) : ControlAutomationPeer(owner), IRangeValueProvider
    {
        private double _value = owner.Value;

        private ClockDial Dial => (ClockDial)Owner;

        public bool IsReadOnly => false;

        public double LargeChange => Dial.IsMinuteDial ? 5 : 1;

        public double Maximum => Dial.Range.Maximum;

        public double Minimum => Dial.Range.Minimum;

        public double SmallChange => 1;

        public double Value => Dial.Value;

        public void RaiseValueChanged()
        {
            var value = Dial.Value;
            RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, _value, value);
            _value = value;
        }

        public void SetValue(double value) => Dial.SetDisplayedValue((int)Math.Round(value));

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Slider;
    }
}
