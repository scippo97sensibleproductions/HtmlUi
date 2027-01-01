#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Layout;

/// <summary>
/// The shapes of an inline svg (rect, circle, ellipse, line, polyline, polygon and path with
/// M/L/H/V/Z/C/Q), parsed once with their fills. Unsupported children are skipped silently,
/// as browsers skip what they cannot draw; strokes are not drawn (fills only for now).
/// </summary>
internal sealed class SvgPicture
{
    public SvgPicture(float viewX, float viewY, float viewW, float viewH, List<(Color4 Color, (float X, float Y)[] Points)> shapes)
    {
        ViewX = viewX;
        ViewY = viewY;
        ViewW = viewW;
        ViewH = viewH;
        Shapes = shapes;
    }

    public float ViewX { get; }
    public float ViewY { get; }
    public float ViewW { get; }
    public float ViewH { get; }

    /// <summary>Filled shapes in document order, points in viewBox coordinates.</summary>
    public List<(Color4 Color, (float X, float Y)[] Points)> Shapes { get; }

    /// <summary>Parses an svg element subtree; null when it has no viewBox and no width/height, or no shapes at all.</summary>
    public static SvgPicture? Parse(Element svg)
    {
        var shapes = new List<(Color4, (float, float)[])>();
        float viewX = 0f, viewY = 0f, viewW = 0f, viewH = 0f;
        bool hasViewBox = false;
        if (svg.GetAttribute("viewBox") is { } viewBoxText
            && viewBoxText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries) is { Length: 4 } parts
            && TryNum(parts[0], out viewX) && TryNum(parts[1], out viewY)
            && TryNum(parts[2], out viewW) && TryNum(parts[3], out viewH)
            && viewW > 0f && viewH > 0f)
        {
            hasViewBox = true;
        }
        foreach (Element child in svg.Subtree())
        {
            if (ReferenceEquals(child, svg)) continue;
            Color4 fill = FillOf(child);
            if (fill.A <= 0f) continue;
            (float X, float Y)[]? points = child.TagName switch
            {
                "rect" => Rect(child),
                "circle" => Circle(child),
                "ellipse" => Ellipse(child),
                "line" => Line(child),
                "polyline" => Points(child),
                "polygon" => Points(child),
                "path" => Path(child),
                _ => null,
            };
            if (points is { Length: >= 3 }) shapes.Add((fill, points));
        }
        if (shapes.Count == 0) return null;
        if (!hasViewBox)
        {
            viewX = viewY = 0f;
            viewW = viewH = 0f;
            foreach (var (_, points) in shapes)
                foreach (var (x, y) in points)
                {
                    viewW = Math.Max(viewW, x);
                    viewH = Math.Max(viewH, y);
                }
            if (viewW <= 0f || viewH <= 0f) return null;
        }
        return new SvgPicture(viewX, viewY, viewW, viewH, shapes);
    }

    private static Color4 FillOf(Element element)
    {
        foreach (Element at in AncestorsAndSelf(element))
        {
            if (at.GetAttribute("fill") is { } fill)
            {
                string f = fill.Trim();
                if (f.Equals("none", StringComparison.OrdinalIgnoreCase)) return Color4.Transparent;
                if (ColorParser.TryParse(f, default, out Color4 named)) return named;
            }
            if (at.GetAttribute("style") is { } style)
            {
                foreach (string part in style.Split(';'))
                {
                    string[] pair = part.Split(':', 2);
                    if (pair.Length == 2 && pair[0].Trim().Equals("fill", StringComparison.OrdinalIgnoreCase)
                        && ColorParser.TryParse(pair[1], default, out Color4 fromStyle)) return fromStyle;
                }
            }
        }
        return Color4.Black;
    }

    private static IEnumerable<Element> AncestorsAndSelf(Element element)
    {
        for (Element? at = element; at != null && at.TagName != "svg"; at = at.ParentElement) yield return at;
    }

    private static (float X, float Y)[]? Rect(Element element)
    {
        if (!Num(element, "x", 0f, out float x) || !Num(element, "y", 0f, out float y)
            || !Num(element, "width", 0f, out float w) || !Num(element, "height", 0f, out float h) || w <= 0f || h <= 0f) return null;
        float rx = NumOr(element, "rx", 0f), ry = NumOr(element, "ry", rx);
        if (rx <= 0f && ry <= 0f) return [(x, y), (x + w, y), (x + w, y + h), (x, y + h)];
        rx = Math.Min(rx, w / 2f);
        ry = Math.Min(ry, h / 2f);
        var points = new List<(float, float)>();
        Arc(points, x + w - rx, y + ry, rx, ry, -90, 0);
        Arc(points, x + w - rx, y + h - ry, rx, ry, 0, 90);
        Arc(points, x + rx, y + h - ry, rx, ry, 90, 180);
        Arc(points, x + rx, y + ry, rx, ry, 180, 270);
        return [.. points];
    }

    private static (float X, float Y)[]? Circle(Element element)
    {
        if (!Num(element, "cx", 0f, out float cx) || !Num(element, "cy", 0f, out float cy) || !Num(element, "r", 0f, out float r) || r <= 0f) return null;
        return EllipsePoints(cx, cy, r, r);
    }

    private static (float X, float Y)[]? Ellipse(Element element)
    {
        if (!Num(element, "cx", 0f, out float cx) || !Num(element, "cy", 0f, out float cy)
            || !Num(element, "rx", 0f, out float rx) || !Num(element, "ry", 0f, out float ry) || rx <= 0f || ry <= 0f) return null;
        return EllipsePoints(cx, cy, rx, ry);
    }

    private static (float X, float Y)[] EllipsePoints(float cx, float cy, float rx, float ry)
    {
        const int Segments = 48;
        var points = new (float, float)[Segments];
        for (int i = 0; i < Segments; i++)
        {
            double angle = i * 2.0 * Math.PI / Segments;
            points[i] = ((float)(cx + Math.Cos(angle) * rx), (float)(cy + Math.Sin(angle) * ry));
        }
        return points;
    }

    private static void Arc(List<(float, float)> points, float cx, float cy, float rx, float ry, double fromDeg, double toDeg)
    {
        const int Steps = 6;
        for (int i = 0; i <= Steps; i++)
        {
            double angle = (fromDeg + (toDeg - fromDeg) * i / Steps) * Math.PI / 180.0;
            points.Add(((float)(cx + Math.Cos(angle) * rx), (float)(cy + Math.Sin(angle) * ry)));
        }
    }

    private static (float X, float Y)[]? Line(Element element)
    {
        if (!Num(element, "x1", 0f, out float x1) || !Num(element, "y1", 0f, out float y1)
            || !Num(element, "x2", 0f, out float x2) || !Num(element, "y2", 0f, out float y2)) return null;
        // A line has no area of its own; give it the thinnest sliver so it shows.
        return [(x1, y1), (x2, y2), (x2, y2 + 0.5f), (x1, y1 + 0.5f)];
    }

    private static (float X, float Y)[]? Points(Element element)
    {
        if (element.GetAttribute("points") is not { } text) return null;
        string[] tokens = text.Replace(',', ' ').Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length < 6 || tokens.Length % 2 != 0) return null;
        var points = new (float, float)[tokens.Length / 2];
        for (int i = 0; i < points.Length; i++)
            if (!TryNum(tokens[i * 2], out float x) || !TryNum(tokens[i * 2 + 1], out float y)) return null;
            else points[i] = (x, y);
        return points;
    }

    /// <summary>Path data subset: M, L, H, V, Z, C, Q (absolute and relative), curves flattened.</summary>
    private static (float X, float Y)[]? Path(Element element)
    {
        if (element.GetAttribute("d") is not { } d) return null;
        var points = new List<(float, float)>();
        float cx = 0f, cy = 0f, startX = 0f, startY = 0f;
        int i = 0;
        char command = '\0';
        bool havePoint = false;
        while (i < d.Length)
        {
            char c = d[i];
            if (char.IsWhiteSpace(c) || c == ',') { i++; continue; }
            if (char.IsLetter(c)) { command = c; i++; continue; }
            if (!TryReadNumber(d, ref i, out float a)) break;
            switch (char.ToUpperInvariant(command))
            {
                case 'M':
                    if (!TryReadNumber(d, ref i, out float my)) return null;
                    cx = IsRelative(command) ? cx + a : a;
                    cy = IsRelative(command) ? cy + my : my;
                    (startX, startY) = (cx, cy);
                    points.Add((cx, cy));
                    havePoint = true;
                    command = IsRelative(command) ? 'l' : 'L';
                    break;
                case 'L':
                    if (!TryReadNumber(d, ref i, out float ly)) return null;
                    cx = IsRelative(command) ? cx + a : a;
                    cy = IsRelative(command) ? cy + ly : ly;
                    points.Add((cx, cy));
                    break;
                case 'H':
                    cx = IsRelative(command) ? cx + a : a;
                    points.Add((cx, cy));
                    break;
                case 'V':
                    cy = IsRelative(command) ? cy + a : a;
                    points.Add((cx, cy));
                    break;
                case 'C':
                    {
                        if (!TryReadNumber(d, ref i, out float x1) || !TryReadNumber(d, ref i, out float y1)
                            || !TryReadNumber(d, ref i, out float x2) || !TryReadNumber(d, ref i, out float y2)
                            || !TryReadNumber(d, ref i, out float x) || !TryReadNumber(d, ref i, out float y)) return null;
                        bool rel = IsRelative(command);
                        float p0x = cx, p0y = cy;
                        float p1x = rel ? cx + x1 : x1, p1y = rel ? cy + y1 : y1;
                        float p2x = rel ? cx + x2 : x2, p2y = rel ? cy + y2 : y2;
                        float p3x = rel ? cx + x : x, p3y = rel ? cy + y : y;
                        for (int s = 1; s <= 16; s++)
                        {
                            float t = s / 16f, u = 1f - t;
                            points.Add((
                                u * u * u * p0x + 3 * u * u * t * p1x + 3 * u * t * t * p2x + t * t * t * p3x,
                                u * u * u * p0y + 3 * u * u * t * p1y + 3 * u * t * t * p2y + t * t * t * p3y));
                        }
                        (cx, cy) = (p3x, p3y);
                        break;
                    }
                case 'Q':
                    {
                        if (!TryReadNumber(d, ref i, out float qx) || !TryReadNumber(d, ref i, out float qy)
                            || !TryReadNumber(d, ref i, out float x) || !TryReadNumber(d, ref i, out float y)) return null;
                        bool rel = IsRelative(command);
                        float p0x = cx, p0y = cy;
                        float p1x = rel ? cx + qx : qx, p1y = rel ? cy + qy : qy;
                        float p2x = rel ? cx + x : x, p2y = rel ? cy + y : y;
                        for (int s = 1; s <= 12; s++)
                        {
                            float t = s / 12f, u = 1f - t;
                            points.Add((u * u * p0x + 2 * u * t * p1x + t * t * p2x, u * u * p0y + 2 * u * t * p1y + t * t * p2y));
                        }
                        (cx, cy) = (p2x, p2y);
                        break;
                    }
                case 'Z':
                    points.Add((startX, startY));
                    (cx, cy) = (startX, startY);
                    break;
                default:
                    return havePoint ? [.. points] : null;
            }
        }
        return points.Count >= 3 ? [.. points] : null;
    }

    private static bool IsRelative(char command) => char.IsLower(command);

    private static bool TryReadNumber(string d, ref int i, out float value)
    {
        value = 0f;
        while (i < d.Length && (char.IsWhiteSpace(d[i]) || d[i] == ',')) i++;
        int start = i;
        if (i < d.Length && (d[i] == '-' || d[i] == '+')) i++;
        bool digits = false;
        while (i < d.Length && (char.IsDigit(d[i]) || d[i] == '.')) { digits |= char.IsDigit(d[i]); i++; }
        if (!digits || start == i) return false;
        return float.TryParse(d.AsSpan(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private static bool TryNum(string text, out float value)
        => float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && float.IsFinite(value);

    private static bool Num(Element element, string attribute, float fallback, out float value)
    {
        value = fallback;
        return element.GetAttribute(attribute) is { } text && TryNum(text.Trim(), out value);
    }

    private static float NumOr(Element element, string attribute, float fallback)
        => Num(element, attribute, fallback, out float value) ? value : fallback;
}
