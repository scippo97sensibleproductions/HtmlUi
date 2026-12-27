#nullable enable
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>
/// The computed value of <c>clip-path</c>: <c>none</c> (empty list) or one polygon of at least
/// three points, given as lengths or percentages of the border box. Other shapes are refused
/// while parsing, so the diagnostic can name <c>polygon()</c> as the supported form.
/// </summary>
public sealed record ClipPathValue
{
    /// <summary>The <c>none</c> value: no clipping.</summary>
    public static readonly ClipPathValue None = new([]);

    /// <summary>The polygon vertices as written; empty for <c>none</c>.</summary>
    public ImmutableArray<ClipPathPoint> Points { get; init; }

    /// <summary>Builds a polygon value from its points.</summary>
    public ClipPathValue(ImmutableArray<ClipPathPoint> points) => Points = points;

    /// <summary>True when the element is not clipped.</summary>
    public bool IsNone => Points.IsDefaultOrEmpty;

    /// <summary>Resolves every point against a border box of the given size, in border-box coordinates.</summary>
    public (float X, float Y)[] Resolve(float width, float height)
    {
        if (IsNone) return [];
        var resolved = new (float X, float Y)[Points.Length];
        for (int i = 0; i < Points.Length; i++)
        {
            var point = Points[i];
            resolved[i] = (point.X.Resolve(width, 0f), point.Y.Resolve(height, 0f));
        }
        return resolved;
    }
}
