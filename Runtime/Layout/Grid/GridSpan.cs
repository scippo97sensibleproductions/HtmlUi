#nullable enable
namespace HtmlUi.Layout;

/// <summary>Neighbouring tracks, counted from the first track of the grid.</summary>
internal readonly record struct GridSpan(int Start, int Length)
{
    /// <summary>The track after the last one.</summary>
    public int End => Start + Length;

    /// <summary>True when the track belongs to the span.</summary>
    public bool Contains(int track) => track >= Start && track < End;
}
