#nullable enable
using System.Collections.Generic;
using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Layout;

/// <summary>One laid-out box in CSS px; geometry is relative to the parent's border box, scrolling is applied at paint.</summary>
public sealed class LayoutBox
{
    /// <summary>Element, ::before/::after, anonymous wrapper, or text.</summary>
    public BoxKind Kind { get; internal init; }

    /// <summary>Element this box belongs to; null for anonymous and text boxes.</summary>
    public Element? Element { get; internal set; }

    /// <summary>Computed style of the box (never mutated by layout; blockification lives in <see cref="Display"/>).</summary>
    public ComputedStyle Style { get; internal set; } = ComputedStyle.Default;

    /// <summary>Parent box, or null at the root.</summary>
    public LayoutBox? Parent { get; internal set; }

    /// <summary>Child boxes in tree order.</summary>
    public IReadOnlyList<LayoutBox> Children => ChildList;

    /// <summary>On the root box: what lies above the whole page and is cut by nothing. These boxes are in no child list.</summary>
    public IReadOnlyList<TopLayerBox> TopLayer { get; internal set; } = [];

    /// <summary>Position in the parent's border box: where the flow put the box, plus the shift of position: relative.</summary>
    public float X { get => FlowX + ShiftX; internal set => FlowX = value; }

    /// <summary>Flow y plus the relative shift.</summary>
    public float Y { get => FlowY + ShiftY; internal set => FlowY = value; }
    /// <summary>Used border-box width.</summary>
    public float Width { get; internal set; }

    /// <summary>Used border-box height.</summary>
    public float Height { get; internal set; }

    /// <summary>Resolved border thicknesses.</summary>
    public Edges<float> Border { get; internal set; }

    /// <summary>Resolved padding.</summary>
    public Edges<float> Padding { get; internal set; }

    /// <summary>Resolved margins (auto already given its share).</summary>
    public Edges<float> Margin { get; internal set; }

    /// <summary>Current horizontal scroll offset; kept by the engine between frames.</summary>
    public float ScrollX { get; set; }

    /// <summary>Current vertical scroll offset.</summary>
    public float ScrollY { get; set; }

    /// <summary>Total scrollable width of the content.</summary>
    public float ScrollWidth { get; internal set; }

    /// <summary>Total scrollable height of the content.</summary>
    public float ScrollHeight { get; internal set; }

    /// <summary>Text painted by this box, relative to it: its own text only, never that of an inline child box.</summary>
    public IReadOnlyList<TextFragment> Fragments => FragmentList;
    /// <summary>Address of the image this box paints, for img and background-image boxes.</summary>
    public string? ImageSource { get; internal set; }

    // Layout works on the lists themselves, which also spares an enumerator for every loop.
    /// <summary>Mutable child list for layout passes.</summary>
    internal List<LayoutBox> ChildList { get; } = [];

    /// <summary>Mutable fragment list for inline layout.</summary>
    internal List<TextFragment> FragmentList { get; } = [];

    /// <summary>Position assigned by normal flow, before the relative shift.</summary>
    internal float FlowX { get; set; }

    /// <summary>Flow y.</summary>
    internal float FlowY { get; set; }

    /// <summary>Offset from position: relative, added to the flow position.</summary>
    internal float ShiftX { get; set; }

    /// <summary>Relative shift y.</summary>
    internal float ShiftY { get; set; }

    /// <summary>What this box and everything in it was made from; null for boxes that are made anew each time.</summary>
    internal BoxOrigin? Origin { get; set; }

    /// <summary>Display after blockification: flex items and absolute boxes are block-level whatever the style says.</summary>
    internal Display Display { get; set; }

    /// <summary>Characters of a Text box; such boxes feed inline layout and stay at size 0.</summary>
    internal string? Text { get; set; }

    /// <summary>True when all in-flow children are inline-level; the box tree never mixes the two kinds.</summary>
    internal bool HasInlineContent { get; set; }

    /// <summary>Natural size of an img or video; null for every other box.</summary>
    internal ReplacedSize? Replaced { get; set; }

    /// <summary>Parsed shapes of an svg box (viewBox + polygons in viewBox units); null for every other box.</summary>
    internal SvgPicture? Svg { get; set; }

    /// <summary>Content width of a text field or slider while its style leaves the width open; null for every other box.</summary>
    internal float? FieldWidth { get; set; }

    /// <summary>Form controls are only as wide as they need, also where another box fills its parent. A flex container or two insets may still stretch them.</summary>
    internal bool IsControl => Kind == BoxKind.Element && Element != null && FormControls.IsControl(Element);

    /// <summary>Where the box would be in normal flow, relative to its parent; set by the parent's formatting context.</summary>
    internal float StaticX { get; set; }

    /// <summary>Static y.</summary>
    internal float StaticY { get; set; }

    /// <summary>True for a br element, which only ends a line.</summary>
    internal bool IsLineBreak => Kind == BoxKind.Element && Element?.TagName == "br";

    /// <summary>Which part of the box sits at the static position: 0 its start edge, 0.5 its middle, 1 its end edge.</summary>
    internal float StaticAlignX { get; set; }

    /// <summary>Static alignment fraction y.</summary>
    internal float StaticAlignY { get; set; }

    /// <summary>Containing block of an out-of-flow child of a grid, relative to the grid; only valid while the parent is a grid.</summary>
    internal ContainingBlock GridArea { get; set; }

    /// <summary>What BoxLayout remembers about this box for as long as its content stays the same.</summary>
    internal LayoutCache Cache { get; } = new();

    /// <summary>True for absolutely positioned boxes, which take no part in flow.</summary>
    internal bool IsOutOfFlow => Kind != BoxKind.Text && Style.Position is (Position.Absolute or Position.Fixed);

    /// <summary>True for text and inline-level boxes.</summary>
    internal bool IsInlineLevel => Kind == BoxKind.Text || Display is Display.Inline or Display.InlineBlock or Display.InlineFlex or Display.InlineGrid;

    /// <summary>
    /// True when this box lays out its children as items: a flex container or a grid. In both, children are block-level,
    /// their margins do not collapse, and z-index works on them.
    /// </summary>
    public bool IsFlexContainer => Display is Display.Flex or Display.InlineFlex || IsGrid;

    /// <summary>True when this box is a grid.</summary>
    internal bool IsGrid => Display is Display.Grid or Display.InlineGrid;

    /// <summary>Content-box x offset from the border box.</summary>
    internal float ContentX => Border.Left + Padding.Left;

    /// <summary>Content-box y offset.</summary>
    internal float ContentY => Border.Top + Padding.Top;

    /// <summary>Border + padding on both horizontal sides.</summary>
    internal float EdgesX => Border.Left + Padding.Left + Padding.Right + Border.Right;

    /// <summary>Border + padding on both vertical sides.</summary>
    internal float EdgesY => Border.Top + Padding.Top + Padding.Bottom + Border.Bottom;
}
