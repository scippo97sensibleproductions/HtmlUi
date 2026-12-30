#nullable enable
namespace HtmlUi.Layout;

/// <summary>Neighbouring tracks, counted from the first track of the grid.</summary>
internal readonly record struct GridSpan(int Start, int Length)
{
    /// <summary>The track after the last one, clamped so a hostile start+length cannot wrap negative.</summary>
    public int End
    {
        get
        {
            long end = (long)Start + Length;
            return end > int.MaxValue ? int.MaxValue : end < int.MinValue ? int.MinValue : (int)end;
        }
    }

    /// <summary>True when the track belongs to the span.</summary>
    public bool Contains(int track) => track >= Start && track < End;
}
