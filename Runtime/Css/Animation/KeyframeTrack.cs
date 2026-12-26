#nullable enable
namespace HtmlUi.Css;

/// <summary>The course of one property through an animation. The stops start at 0, end at 1 and are at least two.</summary>
internal sealed class KeyframeTrack(LonghandHandler property, KeyframeStop[] stops)
{
    private int segment = -1;
    private float position;

    /// <summary>The property this track animates; also the one that knows how to blend its values.</summary>
    public LonghandHandler Property => property;

    /// <summary>Goes to a point of the animation; false when the value stays the same, as between two steps.</summary>
    public bool MoveTo(float progress)
    {
        int next = 0;
        while (next < stops.Length - 2 && stops[next + 1].Offset <= progress) next++;
        float start = stops[next].Offset, span = stops[next + 1].Offset - start;
        float eased = stops[next].Easing.Evaluate(span > 0f ? (progress - start) / span : 1f);
        if (next == segment && eased == position) return false;
        (segment, position) = (next, eased);
        return true;
    }

    /// <summary>Writes the blended value at the current segment/position into the animated style.</summary>
    public void Write(ComputedStyle target) => property.Blend(stops[segment].Style, stops[segment + 1].Style, position, target);
}
