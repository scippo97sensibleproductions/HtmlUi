using System;
using HtmlUi.Css;
using HtmlUi.Layout;

namespace HtmlUi.Tests.Layout;

/// <summary>
/// Box layout for leaf boxes: style Width and Height are the natural border-box size, MinWidth in px is the min-content
/// width. Forced sizes win. The last baseline is the bottom edge. Counts the calls.
/// </summary>
internal sealed class FakeBoxLayout(LayoutContext context) : IBoxLayout
{
    /// <summary>Layout context for this fake.</summary>
    public LayoutContext Context => context;

    /// <summary>Number of Layout calls so far.</summary>
    public int Layouts { get; private set; }

    /// <summary>Resolve edges.</summary>
    public void ResolveEdges(LayoutBox box, float containingWidth)
    {
        BoxSizer.ResolveEdges(box, containingWidth);
        BoxSizer.ResolveMargins(box, containingWidth);
    }

    /// <summary>Measures a box's size range.</summary>
    public SizeRange Measure(LayoutBox box)
    {
        float max = box.Style.Width.Resolve(0f, 0f);
        return new SizeRange(Math.Min(box.Style.MinWidth.Resolve(0f, max), max), max);
    }

    /// <summary>Measure content.</summary>
    public SizeRange MeasureContent(LayoutBox box) => Measure(box);

    /// <summary>Number of Probe calls so far.</summary>
    public int Probes { get; private set; }

    /// <summary>Probes a box size without committing layout.</summary>
    public BoxResult Probe(LayoutBox box, in LayoutInput input)
    {
        Probes++;
        Layouts--;
        return Layout(box, input);
    }

    /// <summary>Lays out a box for real.</summary>
    public BoxResult Layout(LayoutBox box, in LayoutInput input)
    {
        Layouts++;
        ResolveEdges(box, input.ContainingWidth);
        box.Width = input.ForcedWidth ?? box.Style.Width.Resolve(input.ContainingWidth, input.AvailableWidth);
        box.Height = input.ForcedHeight ?? box.Style.Height.Resolve(input.ContainingHeight, 0f);
        return new BoxResult(box.Width, box.Height, box.Height, box.Height, MarginStrut.Of(box.Margin.Top), MarginStrut.Of(box.Margin.Bottom), false);
    }
}
