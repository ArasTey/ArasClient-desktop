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
    private static readonly MotionSpec MaterialMorphSpec = new(470, .95);
    private bool _materialActive, _materialError;
    private double _materialRipple = 1;
    private float _materialHitX, _materialHitY;
    private ArasSpring _materialRejected = new(0);

    /// <summary>A rejected local request, supplied by the UI after the real result.</summary>
    public bool MaterialError
    {
        get => _materialError;
        set { if (_materialError != value) { _materialError = value; if (_materialActive) Sync(); } }
    }

    private readonly record struct MaterialInk(SKColor Container, SKColor OnContainer);
    private sealed record MaterialPalette(MaterialInk IdleInk, MaterialInk WorkingInk, MaterialInk OnlineInk,
        MaterialInk RejectedInk, SKColor HaloInk, SKColor CheckInk, SKColor FocusInk,
        SKColor SuccessSeparator, SKColor ErrorSeparator, SKColor Disabled)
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
                Role("Warning"),Role("Success"),Role("OnPrimaryContainer"),Role("ConnectedContainer"),
                Role("ErrorContainer"),Role("DisabledContent"));
        }
    }
    private MaterialPalette? _materialPalette;
    private readonly record struct MaterialFrame(Rect Area, MaterialPalette Palette, float Busy, float Online, float Rejected, float Size,
        float Phase, float Success, float Wave, float HitX, float HitY, bool Rollover,
        bool Down, bool Focused, bool Loading, bool OnlineNow, bool Error, bool Enabled);

    private void DrawMaterial(DrawingContext context)
    {
        var frame = new MaterialFrame(new(Bounds.Size), _materialPalette ??= MaterialPalette.Resolve(), Unit(_busy.Value), Unit(_online.Value), Unit(_materialRejected.Value),
            (float)_scale.Value, _ringAngle, (float)_sweep, (float)_materialRipple, _materialHitX, _materialHitY,
            _hasMouse, IsPressed, _focusRing, IsConnecting, _confirmed,
            _materialError && !IsConnecting && !IsConnected, IsEffectivelyEnabled);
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
        private static SKPath MakeCircle() { var path = new SKPath(); path.AddCircle(0, 0, 1); return path; }
        private static readonly SKPath ConnectedOutline = MakeCircle();

        public void Render(ImmediateDrawingContext context)
        {
            var feature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
            if (feature is null) return;
            using var lease = feature.Lease();
            var canvas = lease.SkCanvas;
            var diameter = (float)Math.Min(s.Area.Width, s.Area.Height);
            var radius = diameter * .432f * s.Size;
            if (radius < 2) return;

            var mixture = s.Busy + s.Online;
            var phase = mixture > 0 ? s.Busy / mixture : 0;
            var activated = Math.Min(1,mixture);
            var fill = LerpCol(s.Palette.IdleInk.Container,LerpCol(s.Palette.OnlineInk.Container,s.Palette.WorkingInk.Container,phase),activated);
            var ink = LerpCol(s.Palette.IdleInk.OnContainer,LerpCol(s.Palette.OnlineInk.OnContainer,s.Palette.WorkingInk.OnContainer,phase),activated);
            var errorMix = s.Rejected / Math.Max(1,mixture + s.Rejected);
            // Mix the three active channels from their unquantized weights, so cancelling
            // an in-flight request enters/reverses its warning geometry without a color cut.
            if (errorMix > 0)
            {
                var subtotal = 1 - errorMix;
                var activePart = Math.Min(1, mixture / Math.Max(.0001f, subtotal));
                fill = LerpCol(LerpCol(s.Palette.IdleInk.Container,LerpCol(s.Palette.OnlineInk.Container,s.Palette.WorkingInk.Container,phase),activePart),s.Palette.RejectedInk.Container,errorMix);
                ink = LerpCol(LerpCol(s.Palette.IdleInk.OnContainer,LerpCol(s.Palette.OnlineInk.OnContainer,s.Palette.WorkingInk.OnContainer,phase),activePart),s.Palette.RejectedInk.OnContainer,errorMix);
            }
            // The UI disables connect while a transition is in progress. Don't dim
            // the busy glyph: it is evidence of ongoing work, not an idle disabled action.
            if (!s.Enabled && !s.Loading && !s.OnlineNow && !s.Error)
                fill = LerpCol(fill, s.Palette.Disabled, .46f);

            using var paint = new SKPaint { IsAntialias = true, Color = fill,
                StrokeJoin = SKStrokeJoin.Round, StrokeCap = SKStrokeCap.Round };
            using var transient = (s.Busy,s.Online,s.Rejected) is (0,0,0) or (1,0,0) or (0,1,0) or (0,0,1)
                ? null : BuildPath(s.Busy,s.Online,s.Rejected);
            var shape = transient ?? (s.Busy == 1 ? WorkOutline : s.Online == 1 ? ConnectedOutline : s.Rejected == 1 ? RejectedOutline : IdleOutline);

            canvas.Save();
            canvas.Translate((float)s.Area.Width * .5f,(float)s.Area.Height * .5f);
            canvas.Scale(radius, radius);
            canvas.DrawPath(shape, paint);

            if (s.Enabled && (s.Rollover || s.Down || s.Wave < 1))
            {
                canvas.Save();
                canvas.ClipPath(shape, SKClipOperation.Intersect, true);
                paint.Color = ink.WithAlpha((byte)(s.Down ? 28 : s.Rollover ? 15 : 0));
                canvas.DrawRect(-1,-1,2,2,paint);
                if (s.Wave < 1)
                {
                    var t = Math.Clamp(s.Wave,0,1);
                    paint.Color = ink.WithAlpha((byte)(38 * (1-t)));
                    canvas.DrawCircle(s.HitX * .8f,s.HitY * .8f, .08f+2.2f*(1-(1-t)*(1-t)),paint);
                }
                canvas.Restore();
            }

            // These are the exact two authoritative paths used by the existing
            // Aras brand renderer. Keep their center and proportions stationary.
            canvas.Save();
            const float logo = 1.30f;
            canvas.Scale(logo/512f,logo/512f);
            canvas.Translate(-256,-256);
            paint.Color = ink;
            canvas.DrawPath(CachedAPath, paint);
            paint.Style = SKPaintStyle.Stroke; paint.StrokeWidth = 11; paint.Color = fill;
            canvas.DrawPath(CachedSwooshPath,paint);
            paint.Style = SKPaintStyle.Fill; paint.Color = ink;
            canvas.DrawPath(CachedSwooshPath,paint);
            canvas.Restore();

            if (s.Loading)
            {
                paint.Color = s.Palette.HaloInk; paint.Style = SKPaintStyle.Stroke; paint.StrokeWidth = .049f;
                var rect = new SKRect(-1.092f,-1.092f,1.092f,1.092f);
                var sweep = 65f + 12f * MathF.Sin(s.Phase * MathF.PI / 90f);
                canvas.DrawArc(rect,s.Phase, sweep,false,paint);
                canvas.DrawArc(rect,s.Phase+180f,sweep,false,paint);
            }

            if (s.Focused)
            {
                paint.Color = s.Palette.FocusInk; paint.Style = SKPaintStyle.Stroke; paint.StrokeWidth = .029f;
                // Keep the entire focus stroke inside the button even at maximum hover scale.
                canvas.DrawCircle(0,0,1.116f,paint);
            }

            if (s.OnlineNow || s.Error)
            {
                var t = s.Error ? s.Rejected : Math.Clamp(s.Success,0,1);
                var arrival = 1 - MathF.Pow(1-t,3);
                if (arrival > .001f)
                {
                    canvas.Save(); canvas.Translate(.704f,.704f); canvas.Scale(arrival);
                    paint.Style = SKPaintStyle.Fill;
                    paint.Color = s.Error ? s.Palette.ErrorSeparator : s.Palette.SuccessSeparator;
                    canvas.DrawCircle(0,0,.278f,paint);
                    paint.Color = s.Error ? s.Palette.RejectedInk.Container : s.Palette.CheckInk;
                    canvas.DrawCircle(0,0,.240f,paint);
                    paint.Color = s.Error ? s.Palette.RejectedInk.OnContainer : s.Palette.OnlineInk.OnContainer;
                    paint.Style = SKPaintStyle.Stroke; paint.StrokeWidth = .045f;
                    if (s.Error)
                    {
                        canvas.DrawLine(0,-.122f,0,.014f,paint);
                        paint.Style = SKPaintStyle.Fill; canvas.DrawCircle(0,.091f,.025f,paint);
                    }
                    else
                    {
                        var trace = Math.Clamp((t-.08f)/.85f,0,1);
                        var f = Math.Min(trace/.35f,1);
                        canvas.DrawLine(-.108f,0,-.108f+.075f*f,.069f*f,paint);
                        if(trace>.35f)
                        {
                            f=(trace-.35f)/.65f;
                            canvas.DrawLine(-.033f,.069f,-.033f+.150f*f,.069f-.159f*f,paint);
                        }
                    }
                    canvas.Restore();
                }
            }
            canvas.Restore();
        }
    }
}
