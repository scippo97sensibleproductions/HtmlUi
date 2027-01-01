#nullable enable
using System;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Flexible boxes.</summary>
internal static class FlexProperties
{
    private static readonly Keywords<FlexDirection> Directions = new(
        ("row", FlexDirection.Row), ("row-reverse", FlexDirection.RowReverse),
        ("column", FlexDirection.Column), ("column-reverse", FlexDirection.ColumnReverse));

    private static readonly Keywords<FlexWrap> Wraps = new(
        ("nowrap", FlexWrap.NoWrap), ("wrap", FlexWrap.Wrap), ("wrap-reverse", FlexWrap.WrapReverse));

    private static readonly (string, Align)[] Positions =
    [
        ("normal", Align.Normal), ("flex-start", Align.Start), ("flex-end", Align.End), ("start", Align.Start), ("end", Align.End),
        ("center", Align.Center), ("stretch", Align.Stretch),
    ];

    private static readonly Keywords<Align> Distributions = new(
        [.. Positions, ("space-between", Align.SpaceBetween), ("space-around", Align.SpaceAround), ("space-evenly", Align.SpaceEvenly)]);

    private static readonly Keywords<Align> ItemPositions = new([.. Positions, ("baseline", Align.Baseline)]);

    private static readonly Keywords<Align> SelfPositions = new([("auto", Align.Auto), .. Positions, ("baseline", Align.Baseline)]);

    private static readonly LonghandHandler Direction = new Longhand<FlexDirection>("flex-direction", s => s.FlexDirection, (s, v) => s.FlexDirection = v, Directions.TryParse)
    {
        Initial = "row", Affects = DirtyKind.Layout, Syntax = Directions.Syntax,
        Description = "The direction in which a flex container lines up its children.", Example = "flex-direction: column",
    };

    private static readonly LonghandHandler Wrap = new Longhand<FlexWrap>("flex-wrap", s => s.FlexWrap, (s, v) => s.FlexWrap = v, Wraps.TryParse)
    {
        Initial = "nowrap", Affects = DirtyKind.Layout, Syntax = Wraps.Syntax,
        Description = "Whether children that do not fit continue on another line.", Example = "flex-wrap: wrap",
    };

    private static readonly LonghandHandler Grow = new Longhand<float>("flex-grow", s => s.FlexGrow, (s, v) => s.FlexGrow = v, Parse.PositiveNumber)
    {
        Initial = "0", Affects = DirtyKind.Layout, Syntax = "<number>", Mix = Mix.PositiveFloat,
        Description = "The share of free space this child takes.", Example = "flex-grow: 1",
    };

    private static readonly LonghandHandler Shrink = new Longhand<float>("flex-shrink", s => s.FlexShrink, (s, v) => s.FlexShrink = v, Parse.PositiveNumber)
    {
        Initial = "1", Affects = DirtyKind.Layout, Syntax = "<number>", Mix = Mix.PositiveFloat,
        Description = "How strongly this child gives way when there is too little space; 0 keeps its size.", Example = "flex-shrink: 0",
    };

    private static readonly LonghandHandler Basis = new Longhand<Length>("flex-basis", s => s.FlexBasis, (s, v) => s.FlexBasis = v, Parse.PositiveLengthOrAuto)
    {
        Initial = "auto", Affects = DirtyKind.Layout, Syntax = "auto | <length> | <percentage>", Mix = Mix.Length,
        Description = "The size of this child before free space is shared out; auto uses its width or height.", Example = "flex-basis: 200px",
    };

    private static readonly LonghandHandler Order = new Longhand<int>("order", s => s.Order, (s, v) => s.Order = v, Parse.Integer)
    {
        Initial = "0", Affects = DirtyKind.Layout, Syntax = "<integer>", Mix = Mix.Int,
        Description = "The place among the children of a flex container or grid; lower numbers come first.", Example = "order: -1",
    };

    private static readonly LonghandHandler JustifyContent = new Longhand<Align>("justify-content", s => s.JustifyContent, (s, v) => s.JustifyContent = v, Distributions.TryParse)
    {
        Initial = "normal", Affects = DirtyKind.Layout, Syntax = Distributions.Syntax,
        Description = "Where a flex container puts its children along its direction, and a grid its columns.", Example = "justify-content: space-between",
    };

    private static readonly LonghandHandler AlignContent = new Longhand<Align>("align-content", s => s.AlignContent, (s, v) => s.AlignContent = v, Distributions.TryParse)
    {
        Initial = "normal", Affects = DirtyKind.Layout, Syntax = Distributions.Syntax,
        Description = "Where a wrapping flex container puts its lines, and a grid its rows.", Example = "align-content: center",
    };

    internal static readonly LonghandHandler AlignItems = new Longhand<Align>("align-items", s => s.AlignItems, (s, v) => s.AlignItems = v, ItemPositions.TryParse)
    {
        Initial = "normal", Affects = DirtyKind.Layout, Syntax = ItemPositions.Syntax,
        Description = "Where a flex container puts its children across its direction, and a grid in the height of their cells.", Example = "align-items: center",
    };

    internal static readonly LonghandHandler AlignSelf = new Longhand<Align>("align-self", s => s.AlignSelf, (s, v) => s.AlignSelf = v, SelfPositions.TryParse)
    {
        Initial = "auto", Affects = DirtyKind.Layout, Syntax = SelfPositions.Syntax,
        Description = "The align-items of the container, overridden for this child.", Example = "align-self: flex-end",
    };

    private static readonly LonghandHandler RowGap = new Longhand<Length>("row-gap", s => s.RowGap, (s, v) => s.RowGap = v, Parse.PositiveLength)
    {
        Initial = "0", Affects = DirtyKind.Layout, Syntax = "<length> | <percentage>", Mix = Mix.Length,
        Description = "Space between the rows of a flex container or grid.", Example = "row-gap: 8px",
    };

    private static readonly LonghandHandler ColumnGap = new Longhand<Length>("column-gap", s => s.ColumnGap, (s, v) => s.ColumnGap = v, Parse.PositiveLength)
    {
        Initial = "0", Affects = DirtyKind.Layout, Syntax = "<length> | <percentage>", Mix = Mix.Length,
        Description = "Space between the columns of a flex container or grid.", Example = "column-gap: 8px",
    };

    private static readonly Keywords<bool> Collapses = new(("separate", false), ("collapse", true));

    private static readonly LonghandHandler BorderSpacing = new Longhand<Length>("border-spacing", s => s.BorderSpacing, (s, v) => s.BorderSpacing = v, Parse.PositiveLength)
    {
        Initial = "0", Affects = DirtyKind.Layout, Syntax = "<length>", Mix = Mix.Length,
        Description = "Space between the cells of a table.", Example = "border-spacing: 4px",
    };

    private static readonly LonghandHandler BorderCollapse = new Longhand<bool>("border-collapse", s => s.BorderCollapse, (s, v) => s.BorderCollapse = v, Collapses.TryParse)
    {
        Initial = "separate", Affects = DirtyKind.Layout, Syntax = Collapses.Syntax,
        Description = "Whether neighbouring table cells share their borders.", Example = "border-collapse: collapse",
    };

    /// <summary>All flex longhands plus the flex, flex-flow, gap and place-content shorthands.</summary>
    public static PropertyHandler[] All { get; } =
    [
        Direction, Wrap, Grow, Shrink, Basis, Order, JustifyContent, AlignContent, AlignItems, AlignSelf, RowGap, ColumnGap, BorderSpacing, BorderCollapse,
        new CustomShorthand("flex", TryApplyFlex, Grow, Shrink, Basis)
        {
            Syntax = "none | auto | <flex-grow> <flex-shrink>? <flex-basis>?",
            Description = "Growing, shrinking and base size in one; a single number shares the space by that number.", Example = "flex: 1 1 200px",
        },
        new AnyOrderShorthand("flex-flow", [Direction, Wrap], [Direction, Wrap])
        {
            Syntax = "<flex-direction> || <flex-wrap>",
            Description = "Direction and wrapping in one.", Example = "flex-flow: row wrap",
        },
        new PairShorthand("gap", RowGap, ColumnGap)
        {
            Syntax = "<row-gap> <column-gap>?",
            Description = "Space between the children of a flex container or grid.", Example = "gap: 8px 16px",
        },
        new PairShorthand("place-content", AlignContent, JustifyContent)
        {
            Syntax = "<align-content> <justify-content>?",
            Description = "align-content and justify-content in one.", Example = "place-content: center",
        },
    ];

    /// <summary>The <c>flex</c> shorthand: none/auto keywords, or grow/shrink/basis in any of CSS's allowed orders.</summary>
    private static bool TryApplyFlex(ComputedStyle target, string value, in ValueContext context)
    {
        if (Parse.IsKeyword(value, "none")) return SetFlex(target, 0f, 0f, Length.Auto);
        if (Parse.IsKeyword(value, "auto")) return SetFlex(target, 1f, 1f, Length.Auto);
        string[] parts = TopLevelSplit.Tokens(value);
        if (parts.Length is 0 or > 3) return false;

        // The numbers stand together, before or after the base size.
        int basisAt = Array.FindIndex(parts, p => !LengthParser.TryParseNumber(p, out _));
        if (basisAt < 0 && parts.Length == 3) basisAt = 2;
        if (basisAt == 1 && parts.Length == 3) return false;
        if (basisAt >= 0 && !Basis.TryApply(target, parts[basisAt], context)) return false;
        string[] numbers = basisAt < 0 ? parts : [.. parts[..basisAt], .. parts[(basisAt + 1)..]];

        float grow = 1f, shrink = 1f;
        if (numbers.Length > 0 && !Parse.PositiveNumber(numbers[0], context, out grow)) return false;
        if (numbers.Length > 1 && !Parse.PositiveNumber(numbers[1], context, out shrink)) return false;
        return SetFlex(target, grow, shrink, basisAt < 0 ? Length.Zero : target.FlexBasis);
    }

    /// <summary>Stores the three flex factors together; always succeeds once they are parsed.</summary>
    private static bool SetFlex(ComputedStyle target, float grow, float shrink, Length basis)
    {
        (target.FlexGrow, target.FlexShrink, target.FlexBasis) = (grow, shrink, basis);
        return true;
    }
}
