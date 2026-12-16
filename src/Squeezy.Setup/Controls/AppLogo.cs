// Squeezy's logo (src/Squeezy.App/Assets/Icons/squeezy.svg) drawn from its shapes, so it can assemble itself: the badge
// pops in, the file drops into it, then the two arrows press in from the sides and the file gives a little squeeze.
// Without animations (or after 1.3 s) it is simply the logo.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Squeezy.Setup.Controls;

public sealed class AppLogo : Control
{
    /// <summary>Plays the entrance when shown; off draws the finished logo.</summary>
    public static readonly StyledProperty<bool> AnimateProperty =
        AvaloniaProperty.Register<AppLogo, bool>(nameof(Animate), true);

    private const double ViewBox = 512;
    private static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(1300);

    // squeezy.svg: the badge's gradient (green to teal, top left to bottom right) and the file's (white to a pale mint).
    private static readonly Rect Badge = new(24, 24, 464, 464);
    private static readonly IBrush BadgeFill = Gradient(("#34D399", "#0E7490"), Badge, diagonal: true);
    private static readonly Geometry FileBody = Geometry.Parse("M206 128 H280 L318 166 V384 H206 Z");
    private static readonly Geometry FileCorner = Geometry.Parse("M280 128 V166 H318 Z");
    private static readonly IBrush Page = Gradient(("#FFFFFF", "#E6FFFA"), FileBody.Bounds, diagonal: false);
    private static readonly IBrush CornerFill = new ImmutableSolidColorBrush(Color.Parse("#99F6E4"));
    private static readonly IPen PagePen = RoundPen(Page, 20);
    private static readonly IPen CornerPen = RoundPen(CornerFill, 12);
    private static readonly (Rect Bounds, IBrush Fill)[] FileLines =
    [
        (new Rect(230, 214, 64, 14), Teal(0.35)),
        (new Rect(230, 246, 48, 14), Teal(0.28)),
        (new Rect(230, 278, 58, 14), Teal(0.22)),
    ];
    private static readonly Geometry LeftArrow = Geometry.Parse("M84 196 L150 256 L84 316");
    private static readonly Geometry RightArrow = Geometry.Parse("M428 196 L362 256 L428 316");
    private static readonly IPen ArrowPen = new Pen(Brushes.White, 34, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);

    private readonly FrameLoop _loop;
    private double _progress;

    static AppLogo()
    {
        AffectsRender<AppLogo>(AnimateProperty);
    }

    public AppLogo()
    {
        // The logo is never mirrored, also in Arabic.
        FlowDirection = FlowDirection.LeftToRight;
        _progress = SetupMotion.Enabled ? 0 : 1;
        _loop = new FrameLoop(this, elapsed =>
        {
            _progress = Math.Min(1, elapsed / Duration);
            InvalidateVisual();
            return _progress < 1;
        });
    }

    public bool Animate { get => GetValue(AnimateProperty); set => SetValue(AnimateProperty, value); }

    /// <summary>Plays the entrance again.</summary>
    public void Replay()
    {
        if (!SetupMotion.Enabled || !Animate)
            return;
        _progress = 0;
        _loop.Restart();
    }

    private static IBrush Teal(double opacity) =>
        new ImmutableSolidColorBrush(Color.FromArgb((byte)Math.Round(255 * opacity), 0x0E, 0x74, 0x90));

    private static IPen RoundPen(IBrush brush, double width) => new Pen(brush, width, lineJoin: PenLineJoin.Round);

    /// <summary>
    /// A two-colour gradient across <paramref name="box"/>, in absolute coordinates, so the fill and its rounding
    /// stroke share one gradient, like the SVG's objectBoundingBox gradient.
    /// </summary>
    private static IBrush Gradient((string From, string To) colours, Rect box, bool diagonal) => new LinearGradientBrush
    {
        StartPoint = new RelativePoint(box.TopLeft, RelativeUnit.Absolute),
        EndPoint = new RelativePoint(diagonal ? box.BottomRight : box.BottomLeft, RelativeUnit.Absolute),
        GradientStops =
        {
            new GradientStop(Color.Parse(colours.From), 0),
            new GradientStop(Color.Parse(colours.To), 1),
        },
    };

    protected override Size MeasureOverride(Size availableSize)
    {
        var side = Math.Min(double.IsInfinity(availableSize.Width) ? 96 : availableSize.Width,
            double.IsInfinity(availableSize.Height) ? 96 : availableSize.Height);
        return new Size(side, side);
    }

    public override void Render(DrawingContext context)
    {
        var progress = Animate && SetupMotion.Enabled ? _progress : 1;
        var side = Math.Min(Bounds.Width, Bounds.Height);
        if (side <= 0)
            return;
        var scale = side / ViewBox;
        var origin = new Point((Bounds.Width - side) / 2, (Bounds.Height - side) / 2);
        var view = Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(origin.X, origin.Y);
        const double c = ViewBox / 2;

        // The badge grows from the middle with a little overshoot.
        var badge = Math.Clamp(progress / 0.4, 0, 1);
        if (badge <= 0)
            return;
        var grow = 0.4 + 0.6 * BackOut(badge);
        using (context.PushTransform(About(c, c, grow, grow) * view))
        using (context.PushOpacity(Math.Min(1, badge * 2)))
            context.DrawRectangle(BadgeFill, null, Badge, 112, 112);

        // The file drops in, then is squeezed a little narrower while the arrows press in, and springs back.
        var file = Math.Clamp((progress - 0.25) / 0.35, 0, 1);
        var press = Math.Clamp((progress - 0.55) / 0.45, 0, 1);
        var squeeze = Math.Sin(press * Math.PI) * 0.12;
        if (file > 0)
        {
            var drop = (1 - BackOut(file)) * -50;
            using (context.PushTransform(About(c, c, 1 - squeeze, 1 + squeeze * 0.4) * Matrix.CreateTranslation(0, drop) * view))
            using (context.PushOpacity(file))
            {
                context.DrawGeometry(Page, PagePen, FileBody);
                context.DrawGeometry(CornerFill, CornerPen, FileCorner);
                foreach (var (bounds, fill) in FileLines)
                    context.DrawRectangle(fill, null, bounds, 7, 7);
            }
        }

        // The arrows slide in from the badge's edges, overshoot into the file and settle.
        if (press > 0)
        {
            var slide = (1 - BackOut(press)) * 60;
            using (context.PushOpacity(Math.Min(1, press * 2.5)))
            {
                using (context.PushTransform(Matrix.CreateTranslation(-slide, 0) * view))
                    context.DrawGeometry(null, ArrowPen, LeftArrow);
                using (context.PushTransform(Matrix.CreateTranslation(slide, 0) * view))
                    context.DrawGeometry(null, ArrowPen, RightArrow);
            }
        }
    }

    private static Matrix About(double x, double y, double scaleX, double scaleY) =>
        Matrix.CreateTranslation(-x, -y) * Matrix.CreateScale(scaleX, scaleY) * Matrix.CreateTranslation(x, y);

    internal static double EaseOut(double t) => 1 - Math.Pow(1 - t, 3);

    internal static double BackOut(double t)
    {
        const double c1 = 1.70158;
        const double c3 = c1 + 1;
        return 1 + c3 * Math.Pow(t - 1, 3) + c1 * Math.Pow(t - 1, 2);
    }
}
