#nullable enable
using System.Collections.Immutable;

namespace HtmlUi.Css;

/// <summary>
/// Fully resolved style of one element or pseudo-element; the initializers carry the CSS initial values.
/// Only the cascade (and the animator, over a copy) writes it; everyone else reads. Lengths stay as
/// <see cref="Length"/> (px + percent) until layout resolves them against a basis.
/// </summary>
public sealed class ComputedStyle
{
    /// <summary>Box generation: none, block, inline, inline-block, flex, inline-flex, grid or inline-grid.</summary>
    public Display Display { get; internal set; } = Display.Inline;

    /// <summary>static (normal flow), relative, absolute or fixed.</summary>
    public Position Position { get; internal set; } = Position.Static;

    /// <summary>Whether width/height cover content only or also padding and border.</summary>
    public BoxSizing BoxSizing { get; internal set; } = BoxSizing.ContentBox;

    /// <summary>What happens to content sticking out left/right.</summary>
    public Overflow OverflowX { get; internal set; } = Overflow.Visible;

    /// <summary>What happens to content sticking out top/bottom.</summary>
    public Overflow OverflowY { get; internal set; } = Overflow.Visible;

    /// <summary>Hidden boxes are not drawn but still take space.</summary>
    public Visibility Visibility { get; internal set; } = Visibility.Visible;

    /// <summary>False lets pointer events pass through to what is behind.</summary>
    public bool PointerEvents { get; internal set; } = true;

    /// <summary>Stacking order of a positioned box; null is <c>auto</c> (document order).</summary>
    public int? ZIndex { get; internal set; }

    /// <summary>0 (invisible) to 1; multiplies into descendants (no offscreen group).</summary>
    public float Opacity { get; internal set; } = 1f;

    /// <summary>Colour and blur operations applied to the whole rendered box and its descendants.</summary>
    public CssFilters Filter { get; internal set; } = CssFilters.None;

    /// <summary>Used width, before layout clamps (min/max, box-sizing).</summary>
    public Length Width { get; internal set; } = Length.Auto;

    /// <summary>Used height.</summary>
    public Length Height { get; internal set; } = Length.Auto;

    /// <summary>Smallest width; <c>auto</c> means the content size on flex items, else 0.</summary>
    public Length MinWidth { get; internal set; } = Length.Auto;

    /// <summary>Smallest height.</summary>
    public Length MinHeight { get; internal set; } = Length.Auto;

    /// <summary>Largest width; <c>none</c> is no limit.</summary>
    public Length MaxWidth { get; internal set; } = Length.None;

    /// <summary>Largest height.</summary>
    public Length MaxHeight { get; internal set; } = Length.None;

    /// <summary>width/height ratio when only one is set; null is <c>auto</c>.</summary>
    public float? AspectRatio { get; internal set; }

    /// <summary>Space outside the border; <c>auto</c> margins absorb free space.</summary>
    public Edges<Length> Margin { get; internal set; } = new Edges<Length>(Length.Zero);

    /// <summary>Space inside the border, around the content.</summary>
    public Edges<Length> Padding { get; internal set; } = new Edges<Length>(Length.Zero);

    /// <summary>Distances from the containing block (top/right/bottom/left offsets).</summary>
    public Edges<Length> Inset { get; internal set; } = new Edges<Length>(Length.Auto);

    /// <summary>Border thicknesses in px (already zeroed on sides without a style).</summary>
    public Edges<float> BorderWidth { get; internal set; } = new Edges<float>(0f);

    /// <summary>Border colours; default to the text colour per side.</summary>
    public Edges<Color4> BorderColor { get; internal set; } = new Edges<Color4>(Color4.Black);

    /// <summary>Border styles; only solid draws.</summary>
    public Edges<global::HtmlUi.Css.BorderStyle> BorderStyle { get; internal set; } = new Edges<global::HtmlUi.Css.BorderStyle>(global::HtmlUi.Css.BorderStyle.None);

    /// <summary>Corner radii (lengths or percents of the box).</summary>
    public Corners<Length> BorderRadius { get; internal set; } = new Corners<Length>(Length.Zero);

    /// <summary>The picture drawn in place of the border, cut into nine slices.</summary>
    public BorderImage BorderImage { get; internal set; } = BorderImage.Initial;

    /// <summary>Main direction of a flex container.</summary>
    public FlexDirection FlexDirection { get; internal set; } = FlexDirection.Row;

    /// <summary>Whether flex items that do not fit wrap to another line.</summary>
    public FlexWrap FlexWrap { get; internal set; } = FlexWrap.NoWrap;

    /// <summary>Share of free main space this item takes (0 keeps its base size).</summary>
    public float FlexGrow { get; internal set; }

    /// <summary>How strongly this item shrinks when space is short.</summary>
    public float FlexShrink { get; internal set; } = 1f;

    /// <summary>Base main size before free space is shared; <c>auto</c> uses width/height.</summary>
    public Length FlexBasis { get; internal set; } = Length.Auto;

    /// <summary>Visual order among flex siblings; lower comes first.</summary>
    public int Order { get; internal set; }

    /// <summary>Distribution of items along the main axis.</summary>
    public Align JustifyContent { get; internal set; } = Align.Normal;

    /// <summary>Alignment of items across the axis.</summary>
    public Align AlignItems { get; internal set; } = Align.Normal;

    /// <summary>This item's alignment, overriding the container's (<c>auto</c> = inherit).</summary>
    public Align AlignSelf { get; internal set; } = Align.Auto;

    /// <summary>Distribution of wrapped lines across the axis.</summary>
    public Align AlignContent { get; internal set; } = Align.Normal;

    /// <summary>Space between rows of a flex container.</summary>
    public Length RowGap { get; internal set; } = Length.Zero;

    /// <summary>Space between columns of a flex container.</summary>
    public Length ColumnGap { get; internal set; } = Length.Zero;

    /// <summary>Space between table cells (border-spacing); 0 outside tables.</summary>
    public Length BorderSpacing { get; internal set; } = Length.Zero;

    /// <summary>True for border-collapse: collapse (shared cell borders).</summary>
    public bool BorderCollapse { get; internal set; }

    /// <summary>Written columns of a grid.</summary>
    public GridTemplate GridTemplateColumns { get; internal set; } = GridTemplate.None;

    /// <summary>Written rows of a grid.</summary>
    public GridTemplate GridTemplateRows { get; internal set; } = GridTemplate.None;

    /// <summary>Named areas of a grid (grid-template-areas).</summary>
    public GridAreas GridTemplateAreas { get; internal set; } = GridAreas.None;

    /// <summary>The area a grid child names (grid-area), or "" when it names none.</summary>
    public string GridArea { get; internal set; } = "";

    /// <summary>Sizes of the columns a grid adds, used in turn.</summary>
    public ImmutableArray<GridTrackSize> GridAutoColumns { get; internal set; } = [GridTrackSize.Auto];

    /// <summary>Sizes of the rows a grid adds, used in turn.</summary>
    public ImmutableArray<GridTrackSize> GridAutoRows { get; internal set; } = [GridTrackSize.Auto];

    /// <summary>How grid children without a place are given one.</summary>
    public GridAutoFlow GridAutoFlow { get; internal set; } = GridAutoFlow.Row;

    /// <summary>Left edge of a grid child.</summary>
    public GridLine GridColumnStart { get; internal set; }

    /// <summary>Right edge of a grid child.</summary>
    public GridLine GridColumnEnd { get; internal set; }

    /// <summary>Top edge of a grid child.</summary>
    public GridLine GridRowStart { get; internal set; }

    /// <summary>Bottom edge of a grid child.</summary>
    public GridLine GridRowEnd { get; internal set; }

    /// <summary>Horizontal place of grid children in their cells.</summary>
    public Align JustifyItems { get; internal set; } = Align.Normal;

    /// <summary>This grid child's horizontal place, overriding the container's (<c>auto</c> = the container's).</summary>
    public Align JustifySelf { get; internal set; } = Align.Auto;

    /// <summary>Text colour; also the default border/outline colour.</summary>
    public Color4 Color { get; internal set; } = Color4.Black;

    /// <summary>Font families tried in order, generic names included.</summary>
    public ImmutableArray<string> FontFamily { get; internal set; } = ["sans-serif"];

    /// <summary>Font size in px.</summary>
    public float FontSize { get; internal set; } = 16f;

    /// <summary>Numeric font weight (400 normal, 700 bold).</summary>
    public int FontWeight { get; internal set; } = 400;

    /// <summary>True for italic/oblique faces.</summary>
    public bool Italic { get; internal set; }

    /// <summary>True when digits take one shared width, so numbers do not jitter as they change (tabular-nums).</summary>
    public bool TabularNums { get; internal set; }

    /// <summary>Line height in px, or null for the font's normal height. A factor follows the font size.</summary>
    public float? LineHeight => SpecifiedLineHeight.For(FontSize);

    /// <summary>Extra space added after every character, last one included.</summary>
    public float LetterSpacing { get; internal set; }

    /// <summary>Extra space added after every space character.</summary>
    public float WordSpacing { get; internal set; }

    /// <summary>Reading direction (direction: rtl flips the flex/grid main axis and text alignment).</summary>
    public Direction Direction { get; internal set; } = Direction.Ltr;

    /// <summary>Horizontal placement of each line inside its block.</summary>
    public TextAlign TextAlign { get; internal set; } = TextAlign.Left;

    /// <summary>Whitespace handling and wrapping rules.</summary>
    public WhiteSpace WhiteSpace { get; internal set; } = WhiteSpace.Normal;

    /// <summary>Whether an unbreakable word may break to fit.</summary>
    public OverflowWrap OverflowWrap { get; internal set; } = OverflowWrap.Normal;

    /// <summary>How words may break.</summary>
    public WordBreak WordBreak { get; internal set; } = WordBreak.Normal;

    /// <summary>Case applied to the text before shaping.</summary>
    public TextTransform TextTransform { get; internal set; } = TextTransform.None;

    /// <summary>How overflowing text ends when it cannot fit.</summary>
    public TextOverflow TextOverflow { get; internal set; } = TextOverflow.Clip;

    /// <summary>Placement of an inline box relative to its line neighbours.</summary>
    public VerticalAlign VerticalAlign { get; internal set; } = VerticalAlign.Baseline;

    /// <summary>True when an underline is drawn under the text.</summary>
    public bool Underline { get; internal set; }

    /// <summary>True when a line is drawn through the text.</summary>
    public bool LineThrough { get; internal set; }

    /// <summary>Colour painted behind the background images.</summary>
    public Color4 BackgroundColor { get; internal set; } = Color4.Transparent;

    private ImmutableArray<BackgroundLayer>? backgroundsCache;

    /// <summary>Composed background layers; first on top. Built lazily from <see cref="BackgroundLists"/>.</summary>
    public ImmutableArray<BackgroundLayer> Backgrounds
    {
        get => backgroundsCache ??= BackgroundLists.ToLayers();
        internal set => backgroundsCache = value;
    }

    /// <summary>Mask layers (in practice one gradient).</summary>
    public ImmutableArray<MaskLayer> Masks { get; internal set; } = [];

    /// <summary>The clip shape cutting this element and its subtree (<c>none</c> by default).</summary>
    public ClipPathValue ClipPath { get; internal set; } = ClipPathValue.None;

    /// <summary>Shadows around the border box.</summary>
    public ImmutableArray<Shadow> BoxShadows { get; internal set; } = [];

    /// <summary>Shadows behind the text; the first one is on top.</summary>
    public ImmutableArray<Shadow> TextShadows { get; internal set; } = [];

    /// <summary>How a replaced image fills its box.</summary>
    public ObjectFit ObjectFit { get; internal set; } = ObjectFit.Fill;

    /// <summary>Outline thickness in px (zero without an outline style).</summary>
    public float OutlineWidth { get; internal set; }

    /// <summary>Gap between box and outline; negative moves the outline inside.</summary>
    public float OutlineOffset { get; internal set; }

    /// <summary>Outline colour.</summary>
    public Color4 OutlineColor { get; internal set; } = Color4.Black;

    /// <summary>The transform function list, already resolved against the box by paint.</summary>
    public ImmutableArray<TransformFunction> Transform { get; internal set; } = [];

    /// <summary>Independent translate x.</summary>
    public Length TranslateX { get; internal set; } = Length.Zero;

    /// <summary>Independent translate y.</summary>
    public Length TranslateY { get; internal set; } = Length.Zero;

    /// <summary>Independent rotation in degrees.</summary>
    public float Rotate { get; internal set; }

    /// <summary>Independent horizontal scale factor.</summary>
    public float ScaleX { get; internal set; } = 1f;

    /// <summary>Independent vertical scale factor.</summary>
    public float ScaleY { get; internal set; } = 1f;

    /// <summary>Transform origin x, resolved against the border box.</summary>
    public Length TransformOriginX { get; internal set; } = Length.FromPercent(50f);

    /// <summary>Transform origin y.</summary>
    public Length TransformOriginY { get; internal set; } = Length.FromPercent(50f);

    /// <summary>True for nearest-neighbour image scaling (sharp square pixels).</summary>
    public bool ImagePixelated { get; internal set; }

    private ImmutableArray<AnimationSpec>? animationsCache;
    private ImmutableArray<TransitionSpec>? transitionsCache;

    /// <summary>Running animation definitions. Built lazily from <see cref="AnimationLists"/>.</summary>
    public ImmutableArray<AnimationSpec> Animations
    {
        get => animationsCache ??= AnimationLists.ToSpecs();
        internal set => animationsCache = value;
    }

    /// <summary>Transition definitions. Built lazily from <see cref="TransitionLists"/>.</summary>
    public ImmutableArray<TransitionSpec> Transitions
    {
        get => transitionsCache ??= TransitionLists.ToSpecs();
        internal set => transitionsCache = value;
    }

    /// <summary>Text of a pseudo-element; null means no pseudo box (or <c>normal</c>/<c>none</c>).</summary>
    public string? Content { get; internal set; }

    /// <summary>Cursor keyword under the pointer; reported to the game, not drawn here.</summary>
    public string? Cursor { get; internal set; }

    /// <summary>Line-height as written (factor or px); <see cref="LineHeight"/> resolves it against the font size.</summary>
    internal LineHeight SpecifiedLineHeight { get; set; } = Css.LineHeight.Normal;

    /// <summary>Outline style; kept separate from the width so the adjuster can wire them together.</summary>
    internal BorderStyle OutlineStyle { get; set; } = global::HtmlUi.Css.BorderStyle.None;

    /// <summary>What Backgrounds is made from. Writing invalidates the lazy cache (no eager allocation).</summary>
    internal BackgroundLists BackgroundLists
    {
        get;
        set
        {
            field = value;
            backgroundsCache = null;
        }
    } = BackgroundLists.Initial;

    /// <summary>What Animations is made from. Writing invalidates the lazy cache.</summary>
    internal AnimationLists AnimationLists
    {
        get;
        set
        {
            field = value;
            animationsCache = null;
        }
    } = AnimationLists.Initial;

    /// <summary>What Transitions is made from. Writing invalidates the lazy cache.</summary>
    internal TransitionLists TransitionLists
    {
        get;
        set
        {
            field = value;
            transitionsCache = null;
        }
    } = TransitionLists.Initial;

    /// <summary>Custom properties by name, shared with the parent as long as the element adds none.</summary>
    internal System.Collections.Generic.IReadOnlyDictionary<string, string>? Variables { get; set; }

    /// <summary>The initial value of every property.</summary>
    public static ComputedStyle Default { get; } = new();

    /// <summary>
    /// Initial values for an element with the given text colour: borders start with that colour and medium width.
    /// The resolver sets the width of sides without a style to 0 at the end.
    /// </summary>
    internal static ComputedStyle Initial(Color4 color) => new()
    {
        Color = color,
        BorderColor = new(color),
        OutlineColor = color,
        BorderWidth = new(MediumBorder),
        OutlineWidth = MediumBorder,
    };

    internal const float MediumBorder = 3f;

    /// <summary>Shallow copy; arrays inside are shared because they are treated as immutable.</summary>
    internal ComputedStyle Clone() => (ComputedStyle)MemberwiseClone();

    /// <summary>The style of a block that belongs to no element: it has what this style passes on, and initial values for the rest.</summary>
    public ComputedStyle ForAnonymousBlock()
    {
        var style = new ComputedStyle { Display = Display.Block };
        foreach (var longhand in PropertyTable.Longhands)
            if (longhand.Inherited) longhand.Copy(this, style);
        return style;
    }

    /// <summary>
    /// The style of the text in a closed select: one line that gives way to the arrow and ends in an ellipsis. It clips
    /// a little outside its line, so that a small line-height does not cut letters.
    /// </summary>
    public ComputedStyle ForSelectLabel()
    {
        var style = ForAnonymousBlock();
        Length room = Length.FromPx(FontSize * 0.25f), back = Length.FromPx(FontSize * -0.25f);
        style.Padding = new(room, Length.Zero, room, Length.Zero);
        style.Margin = new(back, Length.Zero, back, Length.Zero);
        style.WhiteSpace = WhiteSpace.NoWrap;
        style.TextOverflow = TextOverflow.Ellipsis;
        style.OverflowX = style.OverflowY = Overflow.Hidden;
        style.FlexGrow = 1f;
        style.MinWidth = Length.Zero;
        return style;
    }

    /// <summary>True when any transform property is set, even one that moves nothing, as CSS says.</summary>
    public bool HasTransform => Transform is { Length: > 0 } || TranslateX != Length.Zero || TranslateY != Length.Zero
        || Rotate != 0f || ScaleX != 1f || ScaleY != 1f;
}
