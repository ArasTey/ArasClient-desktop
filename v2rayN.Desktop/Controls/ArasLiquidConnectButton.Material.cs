using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using ArasClient.Desktop.Motion;
using SkiaSharp;

namespace ArasClient.Desktop.Controls;

// A second presentation of the *same* native button. This layer never starts,
// polls, or makes decisions for the core, and owns no timers or subscriptions.
public sealed partial class ArasLiquidConnectButton
{
    private const float MaterialRadius = .447f;
    private bool _materialActive, _materialError;
    private double _materialRipple = 1;
    private float _materialHitX, _materialHitY;

    /// <summary>A rejected local request, supplied by the UI after the real result.</summary>
    public bool MaterialError
    {
        get => _materialError;
        set { if (_materialError != value) { _materialError = value; if (_materialActive) Sync(); } }
    }

    private readonly record struct MaterialInk(SKColor Container, SKColor OnContainer);
    private sealed record MaterialPalette(MaterialInk IdleInk, MaterialInk WorkingInk, MaterialInk OnlineInk,
        MaterialInk RejectedInk, SKColor HaloInk, SKColor CheckInk, SKColor FocusInk,
        SKColor CanvasInk, SKColor IdleOrnament, SKColor ErrorSeparator, SKColor Disabled)
    {
        internal static MaterialPalette Resolve()
        {
            // Resolve the scoped designer's immutable semantic tokens on UI attach/activation only.
            SKColor Role(string key)
            {
                if (Application.Current?.Resources.TryGetResource("M3" + key + "Color", null, out var resource) == true
                    && resource is Color c) return new(c.R,c.G,c.B,c.A);
                // Transparent is a safe default during a transient root detach.
                return SKColors.Transparent;
            }
            MaterialInk Ink(string key) => new(Role(key),Role("On" + key));
            return new(Ink("Disconnected"), Ink("Connecting"), Ink("Connected"), Ink("Error"),
                Role("Warning"),Role("Success"),Role("OnPrimaryContainer"),Role("Background"),Role("Primary"),
                Role("ErrorContainer"),Role("DisabledContent"));
        }
    }
    private MaterialPalette? _materialPalette;
    private readonly record struct MaterialFrame(Rect Area, MaterialPalette Palette, float Busy, float Online, float Rejected, float Size,
        float Phase, float Check, float Dim, float Ink, float Wave, float HitX, float HitY, bool Focused);

    private void DrawMaterial(DrawingContext context)
    {
        var pose = _pose.Value;
        var frame = new MaterialFrame(new(Bounds.Size), _materialPalette ??= MaterialPalette.Resolve(),
            Unit(pose.Busy), Unit(pose.Online), Unit(pose.Rejected), (float)_scale.Value, _ringAngle,
            Unit(pose.Check), Unit(pose.DisabledInk), (float)Math.Clamp(pose.InteractionInk,0,28),
            (float)_materialRipple, _materialHitX, _materialHitY, _focusRing);
        context.Custom(new MaterialDrawOp(frame));
    }

    private sealed class MaterialDrawOp(MaterialFrame s) : ICustomDrawOperation
    {
        public Rect Bounds => s.Area;
        public void Dispose() { }
        public bool Equals(ICustomDrawOperation? other) => other is MaterialDrawOp op && op.Frame == s;
        private MaterialFrame Frame => s;
        public bool HitTest(Point p) => s.Area.Contains(p);

        private static SKPath BuildPath(float busy, float online, float rejected = 0)
        {
            const int n = MaterialConnectionGeometry.Nodes;
            Span<MaterialConnectionGeometry.Vertex> v = stackalloc MaterialConnectionGeometry.Vertex[n];
            MaterialConnectionGeometry.Fill(v, busy, online, rejected);
            var path = new SKPath();
            path.MoveTo(v[0].X, v[0].Y);
            // Periodic Catmull–Rom → closed cubic Bézier. One contour throughout.
            for (var i = 0; i < n; i++)
            {
                var a = v[(i + n - 1) % n]; var b = v[i];
                var c = v[(i + 1) % n]; var d = v[(i + 2) % n];
                path.CubicTo(b.X + (c.X-a.X)/6, b.Y + (c.Y-a.Y)/6,
                    c.X - (d.X-b.X)/6, c.Y - (d.Y-b.Y)/6, c.X,c.Y);
            }
            path.Close();
            return path;
        }

        // Reused immutable outlines for settled states. Intermediates live for one draw only.
        private static readonly SKPath IdleOutline = BuildPath(0, 0), WorkOutline = BuildPath(1, 0), RejectedOutline = BuildPath(0, 0, 1);
        private static readonly SKPath ConnectedOutline = BuildPath(0, 1);

        // Import the original branded alpha silhouette once. In particular, the sharp
        // diagonals, negative spaces and hook belong to the shipped 512px PNG.
        // Skia tints alpha-only images with the current paint without recolouring
        // the full-colour artwork used by the window chrome.
        private static readonly Lazy<SKImage> BrandMask = new(() =>
        {
            using var stream = AssetLoader.Open(new Uri("avares://ArasClient/Assets/ArasClientLogo.png"));
            using var original = SKBitmap.Decode(stream);
            using var mask = new SKBitmap();
            if (original is null || !original.ExtractAlpha(mask))
                throw new InvalidDataException("Unreadable embedded ArasClient logo.");
            mask.SetImmutable();
            return SKImage.FromBitmap(mask);
        });
        private static readonly SKSamplingOptions MarkSampling = new(SKFilterMode.Linear);
        private static SKPath Sparkle()
        {
            var p = new SKPath();
            p.MoveTo(0,-1);
            p.CubicTo(.17f,-.33f,.30f,-.17f,1,0);
            p.CubicTo(.34f,.15f,.16f,.32f,0,1);
            p.CubicTo(-.16f,.32f,-.34f,.15f,-1,0);
            p.CubicTo(-.30f,-.17f,-.17f,-.33f,0,-1);
            p.Close(); return p;
        }
        private static readonly SKPath StarMark = Sparkle();
        private static SKPath Signal()
        {
            var p = new SKPath();
            p.MoveTo(-.13f,-.16f); p.QuadTo(.02f,-.12f,.10f,.09f);
            p.MoveTo(-.08f,-.27f); p.QuadTo(.10f,-.22f,.20f,-.075f);
            return p;
        }
        private static readonly SKPath SignalMark = Signal();
        private static void Satellite(SKCanvas c, SKPath path, float x, float y,
            float sx, float sy, SKPaint p)
        {
            c.Save(); c.Translate(x,y); c.Scale(sx,sy); c.DrawPath(path,p); c.Restore();
        }

        private static SKColor Mix(SKColor idle, SKColor work, SKColor online, SKColor error,
            MaterialConnectionGeometry.Weights w)
        {
            byte C(byte a, byte b, byte c, byte d) =>
                (byte)Math.Clamp(MathF.Round(a*w.Idle + b*w.Busy + c*w.Online + d*w.Rejected), 0, 255);
            return new(C(idle.Red, work.Red, online.Red, error.Red), C(idle.Green, work.Green, online.Green, error.Green),
                C(idle.Blue, work.Blue, online.Blue, error.Blue), C(idle.Alpha, work.Alpha, online.Alpha, error.Alpha));
        }

        private static SKColor Fade(SKColor color, float opacity) =>
            color.WithAlpha((byte)Math.Clamp(MathF.Round(color.Alpha * opacity), 0, 255));

        public void Render(ImmediateDrawingContext context)
        {
            var feature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
            if (feature is null) return;
            using var lease = feature.Lease();
            var canvas = lease.SkCanvas;
            var diameter = (float)Math.Min(s.Area.Width, s.Area.Height);
            var radius = diameter * MaterialRadius * s.Size;
            if (radius < 2) return;

            // Color and geometry use the same continuous weights. Blend once from the
            // original role colors, with no intermediate 8-bit rounding or raw-state cut.
            var w = MaterialConnectionGeometry.Normalize(s.Busy, s.Online, s.Rejected);
            var fill = Mix(s.Palette.IdleInk.Container, s.Palette.WorkingInk.Container, s.Palette.OnlineInk.Container,
                s.Palette.RejectedInk.Container, w);
            var ink = Mix(s.Palette.IdleInk.OnContainer, s.Palette.WorkingInk.OnContainer, s.Palette.OnlineInk.OnContainer,
                s.Palette.RejectedInk.OnContainer, w);
            fill = LerpCol(fill, s.Palette.Disabled, .46f * s.Dim);

            using var paint = new SKPaint { IsAntialias = true, Color = fill,
                StrokeJoin = SKStrokeJoin.Round, StrokeCap = SKStrokeCap.Round };
            using var transient = (s.Busy,s.Online,s.Rejected) is (0,0,0) or (1,0,0) or (0,1,0) or (0,0,1)
                ? null : BuildPath(s.Busy,s.Online,s.Rejected);
            var shape = transient ?? (s.Busy == 1 ? WorkOutline : s.Online == 1 ? ConnectedOutline : s.Rejected == 1 ? RejectedOutline : IdleOutline);

            canvas.Save();
            canvas.Translate((float)s.Area.Width * .5f,(float)s.Area.Height * .5f);
            canvas.Scale(radius, radius);
            canvas.DrawPath(shape, paint);

            if (s.Ink >= .5f || s.Wave < 1)
            {
                canvas.Save();
                canvas.ClipPath(shape, SKClipOperation.Intersect, true);
                paint.Color = ink.WithAlpha((byte)MathF.Round(s.Ink));
                canvas.DrawRect(-1,-1,2,2,paint);
                if (s.Wave < 1)
                {
                    var t = Math.Clamp(s.Wave,0,1);
                    paint.Color = ink.WithAlpha((byte)(38 * (1-t)));
                    canvas.DrawCircle(s.HitX,s.HitY, .08f+2.2f*(1-(1-t)*(1-t)),paint);
                }
                canvas.Restore();
            }

            // The PNG's native ink bounds are (28,86)..(484,425). With a
            // square destination the exact original aspect is preserved at every DPI.
            paint.Style = SKPaintStyle.Fill; paint.Color = ink;
            canvas.DrawImage(BrandMask.Value, new SKRect(-.720f,-.720f,.720f,.720f), MarkSampling, paint);

            // Static when settled: no idle animation lease. Progress weights come
            // from the same interruption-safe state morph as the core silhouette.
            var room = .5f * (float)s.Area.Width / radius;
            var ornamentOpacity = Math.Clamp((room-1.10f)/.38f,0,1);
            var idleOpacity = ornamentOpacity * w.Idle;
            var onlineOpacity = ornamentOpacity * w.Online;
            if (idleOpacity > .002f)
            {
                var dx = Math.Min(1.265f, room-.145f);
                paint.Color = s.Palette.IdleOrnament.WithAlpha((byte)(244*idleOpacity));
                Satellite(canvas,StarMark,-dx,-.19f,.125f,.125f,paint);
                Satellite(canvas,StarMark,dx,.26f,.125f,.125f,paint);
            }
            if (onlineOpacity > .002f)
            {
                var dx = Math.Min(1.31f,room-.24f);
                paint.Style = SKPaintStyle.Stroke;
                paint.StrokeWidth = .044f;
                paint.Color = s.Palette.OnlineInk.Container.WithAlpha((byte)(245*onlineOpacity));
                Satellite(canvas,SignalMark,dx,-.07f,1,1,paint);
                Satellite(canvas,SignalMark,-dx,-.07f,-1,1,paint);
            }

            var halo = Fade(s.Palette.HaloInk, s.Busy);
            if (halo.Alpha > 0)
            {
                paint.Color = halo; paint.Style = SKPaintStyle.Stroke; paint.StrokeWidth = .049f;
                var rect = new SKRect(-1.092f,-1.092f,1.092f,1.092f);
                var sweep = 65f + 12f * MathF.Sin(s.Phase * MathF.PI / 90f);
                canvas.DrawArc(rect,s.Phase, sweep,false,paint);
                canvas.DrawArc(rect,s.Phase+180f,sweep,false,paint);
            }

            if (s.Focused)
            {
                paint.Color = s.Palette.FocusInk; paint.Style = SKPaintStyle.Stroke; paint.StrokeWidth = .029f;
                // Keep the entire focus stroke inside the button even at maximum hover scale.
                canvas.DrawCircle(0,0,1.078f,paint);
            }

            var badge = Math.Min(1, s.Check + s.Rejected);
            if (badge > .001f)
            {
                var danger = s.Rejected / (s.Check + s.Rejected);
                var arrival = 1 - MathF.Pow(1-badge,3);
                canvas.Save(); canvas.Translate(.615f,.675f); canvas.Scale(.86f + .14f*arrival);
                paint.Style = SKPaintStyle.Fill;
                paint.Color = Fade(LerpCol(s.Palette.OnlineInk.Container, s.Palette.ErrorSeparator, danger), badge);
                canvas.DrawCircle(0,0,.250f,paint);
                paint.Color = Fade(LerpCol(s.Palette.CanvasInk, s.Palette.RejectedInk.Container, danger), badge);
                canvas.DrawCircle(0,0,.213f,paint);
                paint.Style = SKPaintStyle.Stroke; paint.StrokeWidth = .045f;
                if (s.Check > .001f)
                {
                    paint.Color = Fade(s.Palette.CheckInk, s.Check * (1-danger));
                    var trace = Math.Clamp((s.Check-.04f)/.88f,0,1);
                    var f = Math.Min(trace/.35f,1);
                    canvas.DrawLine(-.108f,0,-.108f+.075f*f,.069f*f,paint);
                    if(trace>.35f)
                    {
                        f=(trace-.35f)/.65f;
                        canvas.DrawLine(-.033f,.069f,-.033f+.150f*f,.069f-.159f*f,paint);
                    }
                }
                if (s.Rejected > .001f)
                {
                    paint.Color = Fade(s.Palette.RejectedInk.OnContainer, s.Rejected * danger);
                    canvas.DrawLine(0,-.122f,0,.014f,paint);
                    paint.Style = SKPaintStyle.Fill; canvas.DrawCircle(0,.091f,.025f,paint);
                }
                canvas.Restore();
            }
            canvas.Restore();
        }
    }
}
