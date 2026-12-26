#nullable enable
using System.Collections.Generic;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>The paint order of one laid-out tree with the clips its steps refer to. The buffers are reused between builds.</summary>
internal sealed class PaintSequence
{
    /// <summary>Clip node per clipping box, so a box reached twice keeps one node.</summary>
    private readonly Dictionary<LayoutBox, int> clipOfBox = [];

    /// <summary>Steps in paint order.</summary>
    public List<PaintStep> Steps { get; } = [];

    /// <summary>Clips by index; a step names the innermost clip that applies to it.</summary>
    public List<ClipNode> Clips { get; } = [];

    /// <summary>The clip a box puts around its children; a box reached twice keeps the one it has.</summary>
    public int ClipOf(LayoutBox box, in PaintStep own)
    {
        if (clipOfBox.TryGetValue(box, out int known)) return known;
        var (x, y) = BoxGeometry.PaddingOrigin(box);
        var (width, height) = BoxGeometry.PaddingSize(box);
        var radii = BoxGeometry.InnerRadii(box, BoxGeometry.BorderRadii(box));
        Clips.Add(new ClipNode(new ClipRect(x, y, width, height, radii, own.World), own.World.Invert(), own.Clip));
        return clipOfBox[box] = Clips.Count - 1;
    }

    /// <summary>Empties steps, clips and the box map for the next build.</summary>
    public void Clear()
    {
        Steps.Clear();
        Clips.Clear();
        clipOfBox.Clear();
    }
}
