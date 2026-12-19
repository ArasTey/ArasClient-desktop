namespace ArasClient.Desktop.Controls;

/// <summary>
/// A single closed silhouette with stable angular correspondence. These coefficients
/// are computed once, never by parsing paths or performing per-frame trigonometry.
/// The four endpoint outlines all have optical center (0,0) and equal winding.
/// </summary>
internal static class MaterialConnectionGeometry
{
    public const int Nodes = 96;
    internal readonly record struct Vertex(float X, float Y);
    private static readonly Vertex[] Star = new Vertex[Nodes];
    private static readonly Vertex[] Cookie = new Vertex[Nodes];
    private static readonly Vertex[] Diamond = new Vertex[Nodes];

    private static readonly Vertex[] Warning = new Vertex[Nodes];

    static MaterialConnectionGeometry()
    {
        for (var i = 0; i < Nodes; i++)
        {
            var angle = i * (2 * Math.PI / Nodes);
            var x = Math.Cos(angle); var y = Math.Sin(angle);
            // The peaks of the eight-point offline star and twelve-lobed online
            // seal share an optical center. A softened square root places a tighter
            // valley between the round petals without a cusp or a flat shoulder.
            var starRadius = .902 + .098 * Math.Cos(8 * angle);
            var crest = .5 + .5 * Math.Cos(12 * angle);
            const double fillet = .04;
            var petal = (Math.Sqrt(crest + fillet) - Math.Sqrt(fillet)) /
                        (Math.Sqrt(1 + fillet) - Math.Sqrt(fillet));
            var cookieRadius = .908 + .092 * petal;
            // Intersect the same ray with a superellipse turned 45°. p=5 rounds
            // the four tips without introducing cusps or changing vertex order.
            var u = (x + y) / Math.Sqrt(2);
            var v = (x - y) / Math.Sqrt(2);
            const double p = 5;
            var diamondRadius = Math.Pow(2, 1 / p - .5) /
                Math.Pow(Math.Pow(Math.Abs(u), p) + Math.Pow(Math.Abs(v), p), 1 / p);
            // Rounded square for a rejected command; the mark and exclamation, not just
            // the hue, distinguish this result from success or an idle flower.
            const double q = 3.6;
            var warningRadius = Math.Pow(2, 1/q-.5) /
                Math.Pow(Math.Pow(Math.Abs(x),q) + Math.Pow(Math.Abs(y),q),1/q);
            Warning[i] = new((float)(warningRadius*x),(float)(warningRadius*y));
            Star[i] = new((float)(starRadius * x), (float)(starRadius * y));
            Cookie[i] = new((float)(cookieRadius * x), (float)(cookieRadius * y));
            Diamond[i] = new((float)(diamondRadius * x), (float)(diamondRadius * y));
        }
    }

    internal readonly record struct Weights(float Idle, float Busy, float Online, float Rejected);

    internal static Weights Normalize(float busy, float online, float rejected)
    {
        busy = Math.Clamp(busy, 0, 1);
        online = Math.Clamp(online, 0, 1);
        // A rapidly interrupted spring may just overshoot its weights. Project to
        // the convex simplex rather than allowing a negative idle contribution.
        rejected = Math.Clamp(rejected, 0, 1);
        var sum = busy + online + rejected;
        if (sum > 1) { busy /= sum; online /= sum; rejected /= sum; }
        return new(Math.Max(0, 1 - busy - online - rejected), busy, online, rejected);
    }

    public static void Fill(Span<Vertex> path, float busy, float online, float rejected = 0)
    {
        var w = Normalize(busy, online, rejected);
        for (var i = 0; i < Nodes; i++)
            path[i] = new(Star[i].X*w.Idle + Diamond[i].X*w.Busy + Cookie[i].X*w.Online + Warning[i].X*w.Rejected,
                          Star[i].Y*w.Idle + Diamond[i].Y*w.Busy + Cookie[i].Y*w.Online + Warning[i].Y*w.Rejected);
    }
}
