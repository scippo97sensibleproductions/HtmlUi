#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>
/// Turns local geometry into shader vertices: one device px of inflation (three sigma plus one
/// device px for shadows), outer clips cut on the CPU, innermost clip in the shader. Geometry is
/// in CSS px local space and multiplied by the context scale into device space.
/// </summary>
internal sealed class QuadEmitter
{
    /// <summary>Sutherland–Hodgman clipper for outer clips.</summary>
    private readonly PolygonClipper clipper = new();

    /// <summary>Scratch device-space polygon of the shape being emitted.</summary>
    private readonly List<Vector2> polygon = [];

    /// <summary>Vertex indices of the current fan.</summary>
    private readonly List<int> verts = [];

    /// <summary>Pieces of the shape being cut (one per clip-path triangle); kept separate end to end.</summary>
    private readonly List<List<Vector2>> piecesA = [];
    private readonly List<List<Vector2>> piecesB = [];

    /// <summary>Spare piece lists, so cutting allocates only until the pool is warm.</summary>
    private readonly List<List<Vector2>> pool = [];

    /// <summary>Scratch copy of one piece while cutting it against a triangle.</summary>
    private readonly List<Vector2> scratch = [];

    /// <summary>Output list bound by <see cref="Begin"/>.</summary>
    private DisplayList output = new();

    /// <summary>Device px per CSS px for the current build.</summary>
    private float scale = 1f;

    /// <summary>Paint sequence (for clip nodes) of the current build.</summary>
    private PaintSequence sequence = new();

    /// <summary>Fades boxes as one picture; every shape inside such a box is reported to it.</summary>
    public GroupOpacity Groups { get; } = new();

    /// <summary>True while shapes are collected that count as one, such as the letters of a line.</summary>
    private bool isCollecting;
    private DeviceRect collected;
    private DeviceRect collectedDrawn;

    /// <summary>Binds the emitter to one output list, context scale and paint sequence.</summary>
    public void Begin(DisplayList output, float scale, PaintSequence sequence)
    {
        this.output = output;
        this.scale = float.IsFinite(scale) && scale > 0f ? scale : 1f;
        this.sequence = sequence;
        isCollecting = false;
    }

    /// <summary>Device scale for this emitter.</summary>
    public float Scale => scale;

    /// <summary>Emits one rounded-rect shape as an inflated quad.</summary>
    public void Emit(in QuadShape shape, in PaintStep step)
    {
        var (ax, ay) = step.World.AxisMagnitudes();
        float marginX = Margin(shape.Mode, shape.Sigma, ax);
        float marginY = Margin(shape.Mode, shape.Sigma, ay);
        // Only the edges of the shape fade out. Where a tile ends inside it, one pixel more would show the tile's last texel again.
        var (cx, cy, hx, hy) = ShapeBox(shape);
        float left = shape.X - (shape.X <= cx - hx ? marginX : 0f);
        float top = shape.Y - (shape.Y <= cy - hy ? marginY : 0f);
        float right = shape.X + shape.W + (shape.X + shape.W >= cx + hx ? marginX : 0f);
        float bottom = shape.Y + shape.H + (shape.Y + shape.H >= cy + hy ? marginY : 0f);
        polygon.Clear();
        AddDevicePoint(left, top, step.World);
        AddDevicePoint(right, top, step.World);
        AddDevicePoint(right, bottom, step.World);
        AddDevicePoint(left, bottom, step.World);
        EmitPolygonInternal(shape, step);
    }

    /// <summary>Emits a polygon (border sides) in the shape's mode, without rect inflation.</summary>
    public void EmitPolygon(ReadOnlySpan<Vector2> localPoints, in QuadShape shape, in PaintStep step)
    {
        polygon.Clear();
        for (int i = 0; i < localPoints.Length; i++)
        {
            AddDevicePoint(localPoints[i].X, localPoints[i].Y, step.World);
        }
        EmitPolygonInternal(shape, step);
    }

    /// <summary>Inflation in local units so the one-px edge ramp is not clipped.</summary>
    private float Margin(PaintMode mode, float sigma, float axisMagnitude)
    {
        if (mode == PaintMode.Glyph) return 0f;
        float deviceMargin = mode is PaintMode.OuterShadow or PaintMode.InsetShadow
            ? 3f * Math.Max(sigma, 0f) * scale + 1f
            : 1f;
        float margin = scale > 0f && axisMagnitude > 0f
            ? deviceMargin / (scale * axisMagnitude)
            : deviceMargin / Math.Max(scale, 1e-6f);
        return float.IsFinite(margin) && margin > 0f ? margin : 0f;
    }

    /// <summary>Maps a local point to device px into the scratch polygon.</summary>
    private void AddDevicePoint(float localX, float localY, Affine2D world)
    {
        var (dx, dy) = world.TransformPoint(localX, localY);
        polygon.Add(new Vector2(dx * scale, dy * scale));
    }

    /// <summary>
    /// Cuts the shape against its clip chain and fans what remains. When the chain is only
    /// overflow rects the innermost stays in the shader and the common path is unchanged; as
    /// soon as a clip-path polygon is involved every clip cuts on the CPU and the shape is kept
    /// as a list of separate pieces (one per polygon triangle) that are fanned individually.
    /// </summary>
    private void EmitPolygonInternal(in QuadShape shape, in PaintStep step)
    {
        var (cx, cy, hx, hy) = ShapeBox(shape);
        // OuterShadow radii are the hole radii (scaled against the hole box Inner.Bottom/Left),
        // not the shadow box; every other mode scales against its own box.
        var radii = shape.Mode == PaintMode.OuterShadow
            ? BoxGeometry.ScaleRadii(shape.Radii, 2f * shape.Inner.Bottom, 2f * shape.Inner.Left)
            : BoxGeometry.ScaleRadii(shape.Radii, 2f * hx, 2f * hy);
        int innermost = step.Clip;
        bool hasPolygon = step.PolygonClip >= 0 || sequence.HasPolygonClip(innermost);
        if (!hasPolygon)
        {
            var polygon = CutOuterClips(this.polygon, innermost);
            if (polygon.Count < 3) return;
            WriteFan(polygon, shape, step, cx, cy, hx, hy, radii, innermost);
            if (Groups.IsActive) Report(shape, step, DeviceRect.Around(polygon));
            return;
        }
        CutAllPieces(this.polygon, innermost, step.PolygonClip);
        var drawn = DeviceRect.Empty;
        foreach (var piece in piecesA)
        {
            if (piece.Count < 3) continue;
            if (Groups.IsActive) drawn = drawn.Union(DeviceRect.Around(piece));
            // Keep the innermost rounded-rect clip in the shader: CPU cutting against rect clips
            // would lose its corners if we passed -1 here.
            WriteFan(piece, shape, step, cx, cy, hx, hy, radii, innermost);
        }
        Recycle(piecesA);
        if (Groups.IsActive && !drawn.IsEmpty) Report(shape, step, drawn);
    }

    /// <summary>Counts the shapes until <see cref="EndShape"/> as one for the opacity of a group: they touch, but do not lie on each other.</summary>
    public void BeginShape()
    {
        if (!Groups.IsActive) return;
        isCollecting = true;
        (collected, collectedDrawn) = (DeviceRect.Empty, DeviceRect.Empty);
    }

    /// <summary>Ends what <see cref="BeginShape"/> started.</summary>
    public void EndShape()
    {
        if (!isCollecting) return;
        isCollecting = false;
        if (!collectedDrawn.IsEmpty) Groups.Add([collected], collectedDrawn);
    }

    /// <summary>Tells the opacity group where a shape has a colour. The quad is a little larger, so that edges can be smooth.</summary>
    private void Report(in QuadShape shape, in PaintStep step, in DeviceRect quad)
    {
        var drawn = quad;
        if (step.Clip >= 0 && sequence.Clips[step.Clip] is { IsRect: true } clip)
        {
            // This clip is applied by the shader, which softens its edge by up to a pixel.
            var (x, y, w, h) = (clip.Rect.X, clip.Rect.Y, clip.Rect.W, clip.Rect.H);
            var cut = DeviceRect.Around(x, y, x + w, y + h, clip.Rect.Matrix, scale);
            drawn = drawn.Intersect(new DeviceRect(cut.Left - 1f, cut.Top - 1f, cut.Right + 1f, cut.Bottom + 1f));
            if (drawn.IsEmpty) return;
        }
        float reach = shape.Mode == PaintMode.OuterShadow ? 3f * Math.Max(shape.Sigma, 0f) : 0f;
        float left = shape.X - reach, top = shape.Y - reach, right = shape.X + shape.W + reach, bottom = shape.Y + shape.H + reach;
        if (isCollecting)
        {
            collected = collected.Union(DeviceRect.Around(left, top, right, bottom, step.World, scale).Intersect(drawn));
            collectedDrawn = collectedDrawn.Union(drawn);
            return;
        }
        if (shape.Mode != PaintMode.Border)
        {
            Groups.Add([DeviceRect.Around(left, top, right, bottom, step.World, scale).Intersect(drawn)], drawn);
            return;
        }
        // A border leaves its inside free. A side is as wide as its round corners.
        var (inner, radii) = (shape.Inner, shape.Radii);
        float innerTop = top + Math.Max(inner.Top, Math.Max(radii.TopLeft, radii.TopRight));
        float innerRight = right - Math.Max(inner.Right, Math.Max(radii.TopRight, radii.BottomRight));
        float innerBottom = bottom - Math.Max(inner.Bottom, Math.Max(radii.BottomLeft, radii.BottomRight));
        float innerLeft = left + Math.Max(inner.Left, Math.Max(radii.TopLeft, radii.BottomLeft));
        Groups.Add([
            DeviceRect.Around(left, top, right, innerTop, step.World, scale).Intersect(drawn),
            DeviceRect.Around(innerRight, top, right, bottom, step.World, scale).Intersect(drawn),
            DeviceRect.Around(left, innerBottom, right, bottom, step.World, scale).Intersect(drawn),
            DeviceRect.Around(left, top, innerLeft, bottom, step.World, scale).Intersect(drawn),
        ], drawn);
    }

    /// <summary>
    /// Cuts every clip except the innermost (which the shader applies) on the CPU. Used only
    /// for rect-only chains; polygon chains go through <see cref="CutAllPieces"/>.
    /// </summary>
    private List<Vector2> CutOuterClips(List<Vector2> polygon, int clip)
    {
        if (clip < 0 || sequence.Clips.Count == 0) return polygon;
        var result = polygon;
        for (int node = sequence.Clips[clip].Parent; node >= 0; node = sequence.Clips[node].Parent)
        {
            var clipNode = sequence.Clips[node];
            result = clipper.Clip(result, clipNode.Rect, clipNode.Inverse, scale);
            if (result.Count == 0) return result;
        }
        return result;
    }

    /// <summary>
    /// Cuts the shape against its whole clip chain, keeping pieces separate: a polygon clip
    /// splits every piece against each of its triangles, a rect clip cuts every piece against
    /// the rect. The overflow chain (from the innermost index) is cut first, then the escaped
    /// polygon chain that applies on top of it. The result is left in piecesA.
    /// </summary>
    private void CutAllPieces(List<Vector2> shape, int clip, int polygonClip)
    {
        Recycle(piecesA);
        var seed = Rent();
        seed.AddRange(shape);
        piecesA.Add(seed);
        bool currentIsA = true;
        for (int node = clip; node >= 0; node = sequence.Clips[node].Parent)
        {
            ClipInto(node, ref currentIsA);
            if ((currentIsA ? piecesA : piecesB).Count == 0) break;
        }
        for (int node = polygonClip; node >= 0; node = sequence.Clips[node].Parent)
        {
            ClipInto(node, ref currentIsA);
            if ((currentIsA ? piecesA : piecesB).Count == 0) break;
        }
        if (!currentIsA) SwapPieces();
    }

    /// <summary>Cuts the current pieces against one clip node into the other buffer.</summary>
    private void ClipInto(int node, ref bool currentIsA)
    {
        var clipNode = sequence.Clips[node];
        var input = currentIsA ? piecesA : piecesB;
        var output = currentIsA ? piecesB : piecesA;
        Recycle(output);
        if (clipNode.IsRect)
        {
            foreach (var piece in input)
            {
                if (piece.Count == 0) continue;
                var cut = clipper.Clip(piece, clipNode.Rect, clipNode.Inverse, scale);
                if (cut.Count < 3) continue;
                var rented = Rent();
                rented.AddRange(cut);
                output.Add(rented);
            }
        }
        else
        {
            var points = clipNode.Polygon;
            var tris = clipNode.Triangles;
            if (points.Length >= 3 && tris.Length > 0)
            {
                foreach (var piece in input)
                {
                    if (piece.Count == 0) continue;
                    scratch.Clear();
                    scratch.AddRange(piece);
                    for (int t = 0; t + 2 < tris.Length; t += 3)
                    {
                        var cut = clipper.ClipTriangle(scratch, points[tris[t]], points[tris[t + 1]], points[tris[t + 2]], clipNode.Inverse, scale);
                        if (cut.Count < 3) continue;
                        var rented = Rent();
                        rented.AddRange(cut);
                        output.Add(rented);
                    }
                }
            }
            // A degenerate polygon (no triangles) cuts everything away: output stays empty.
        }
        currentIsA = !currentIsA;
    }

    /// <summary>Moves the pieces left in the second buffer into the first, replacing its own.</summary>
    private void SwapPieces()
    {
        Recycle(piecesA);
        piecesA.AddRange(piecesB);
        piecesB.Clear();
    }

    /// <summary>Returns a cleared piece list from the pool, creating one only when the pool is cold.</summary>
    private List<Vector2> Rent()
    {
        int last = pool.Count - 1;
        if (last < 0) return [];
        var piece = pool[last];
        pool.RemoveAt(last);
        return piece;
    }

    /// <summary>Hands a buffer's piece lists back to the pool and empties the buffer.</summary>
    private void Recycle(List<List<Vector2>> buffer)
    {
        foreach (var piece in buffer)
        {
            piece.Clear();
            pool.Add(piece);
        }
        buffer.Clear();
    }

    /// <summary>Center/half-size of the shading box (explicit, or the shape rect).</summary>
    private static (float Cx, float Cy, float Hx, float Hy) ShapeBox(in QuadShape shape)
    {
        float cx = shape.BoxHx > 0f ? shape.BoxCx : shape.X + shape.W * 0.5f;
        float cy = shape.BoxHy > 0f ? shape.BoxCy : shape.Y + shape.H * 0.5f;
        float hx = shape.BoxHx > 0f ? shape.BoxHx : shape.W * 0.5f;
        float hy = shape.BoxHy > 0f ? shape.BoxHy : shape.H * 0.5f;
        return (cx, cy, hx, hy);
    }

    private void WriteFan(List<Vector2> polygon, in QuadShape shape, in PaintStep step,
        float cx, float cy, float hx, float hy, Corners<float> radii, int innermost)
    {
        var world = step.World;
        var (ax, ay) = world.AxisMagnitudes();
        var inverseWorld = world.Invert();
        var clipRadii = new Corners<float>(0f);
        float clipCenterX = 0f, clipCenterY = 0f, clipHalfX = 1e6f, clipHalfY = 1e6f;
        float cax = 1f, cay = 1f;
        ClipNode innerNode = default;
        // Only a rect clip may stay in the shader; a polygon clip is always cut on the CPU and
        // leaves the shader's rectangle clip open.
        bool hasClip = innermost >= 0 && innermost < sequence.Clips.Count && sequence.Clips[innermost].IsRect;
        if (hasClip)
        {
            innerNode = sequence.Clips[innermost];
            clipRadii = innerNode.Rect.Radii;
            clipCenterX = innerNode.Rect.X + innerNode.Rect.W * 0.5f;
            clipCenterY = innerNode.Rect.Y + innerNode.Rect.H * 0.5f;
            clipHalfX = innerNode.Rect.W * 0.5f * scale;
            clipHalfY = innerNode.Rect.H * 0.5f * scale;
            (cax, cay) = innerNode.Rect.Matrix.AxisMagnitudes();
        }
        if (shape.Texture.Kind != TextureKind.None) output.UseTexture(shape.Texture);
        verts.Clear();
        for (int i = 0; i < polygon.Count; i++)
        {
            var p = polygon[i];
            var (lx, ly) = inverseWorld.TransformPoint(p.X / scale, p.Y / scale);
            float clipX = 0f, clipY = 0f;
            if (hasClip)
            {
                var (clx, cly) = innerNode.Inverse.TransformPoint(p.X / scale, p.Y / scale);
                clipX = (clx - clipCenterX) * scale;
                clipY = (cly - clipCenterY) * scale;
            }
            var v = new PaintVertex
            {
                X = p.X, Y = p.Y,
                R = shape.Color.R, G = shape.Color.G, B = shape.Color.B, A = shape.Color.A,
                LX = (lx - cx) * scale, LY = (ly - cy) * scale, HX = hx * scale, HY = hy * scale,
                U = UAt(shape, lx), V = VAt(shape, ly), Mode = (float)shape.Mode, Blur = shape.Sigma * scale,
                RTL = radii.TopLeft * scale, RTR = radii.TopRight * scale,
                RBR = radii.BottomRight * scale, RBL = radii.BottomLeft * scale,
                BT = shape.Inner.Top * scale, BR = shape.Inner.Right * scale,
                BB = shape.Inner.Bottom * scale, BL = shape.Inner.Left * scale,
                CX = clipX, CY = clipY, CHX = clipHalfX, CHY = clipHalfY,
                AX = ax, AY = ay, CAX = cax, CAY = cay,
                CRTL = clipRadii.TopLeft * scale, CRTR = clipRadii.TopRight * scale,
                CRBR = clipRadii.BottomRight * scale, CRBL = clipRadii.BottomLeft * scale,
            };
            Sanitize(ref v);
            verts.Add(output.AddVertex(v));
        }
        for (int i = 1; i + 1 < verts.Count; i++)
        {
            output.AddTriangle(verts[0], verts[i], verts[i + 1]);
        }
    }

    /// <summary>Texture u at a local x within the shape rect.</summary>
    private static float UAt(in QuadShape shape, float localX) =>
        shape.U0 + (localX - shape.X) / (shape.W > 0f ? shape.W : 1f) * (shape.U1 - shape.U0);

    /// <summary>Texture v at a local y.</summary>
    private static float VAt(in QuadShape shape, float localY) =>
        shape.V0 + (localY - shape.Y) / (shape.H > 0f ? shape.H : 1f) * (shape.V1 - shape.V0);

    /// <summary>Replaces non-finite vertex fields and clamps colours/radii so bad styles cannot poison the GPU.</summary>
    private static void Sanitize(ref PaintVertex v)
    {
        v.X = Finite(v.X); v.Y = Finite(v.Y);
        v.R = Finite01(v.R); v.G = Finite01(v.G); v.B = Finite01(v.B); v.A = Finite01(v.A);
        v.LX = Finite(v.LX); v.LY = Finite(v.LY); v.HX = FiniteNonNeg(v.HX); v.HY = FiniteNonNeg(v.HY);
        v.U = Finite(v.U); v.V = Finite(v.V); v.Mode = Finite(v.Mode); v.Blur = FiniteNonNeg(v.Blur);
        v.RTL = FiniteNonNeg(v.RTL); v.RTR = FiniteNonNeg(v.RTR); v.RBR = FiniteNonNeg(v.RBR); v.RBL = FiniteNonNeg(v.RBL);
        v.BT = Finite(v.BT); v.BR = Finite(v.BR); v.BB = Finite(v.BB); v.BL = Finite(v.BL);
        v.CX = Finite(v.CX); v.CY = Finite(v.CY); v.CHX = Finite(v.CHX); v.CHY = Finite(v.CHY);
        v.AX = Finite(v.AX); v.AY = Finite(v.AY); v.CAX = Finite(v.CAX); v.CAY = Finite(v.CAY);
        v.CRTL = FiniteNonNeg(v.CRTL); v.CRTR = FiniteNonNeg(v.CRTR); v.CRBR = FiniteNonNeg(v.CRBR); v.CRBL = FiniteNonNeg(v.CRBL);
        if (v.AX <= 0f) v.AX = 1f;
        if (v.AY <= 0f) v.AY = 1f;
        if (v.CAX <= 0f) v.CAX = 1f;
        if (v.CAY <= 0f) v.CAY = 1f;
    }

    private static float Finite(float v) => float.IsFinite(v) ? v : 0f;

    /// <summary>Finite, or 0 when negative/absent.</summary>
    private static float FiniteNonNeg(float v)
    {
        if (!float.IsFinite(v)) return 0f;
        return v < 0f ? 0f : v;
    }

    /// <summary>Finite colour channel clamped to 0..1.</summary>
    private static float Finite01(float v)
    {
        if (!float.IsFinite(v)) return 0f;
        return Math.Clamp(v, 0f, 1f);
    }
}
