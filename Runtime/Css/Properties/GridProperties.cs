#nullable enable
using System;
using System.Collections.Immutable;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Grids: their tracks, the places of their children, and the alignment that only grids have.</summary>
internal static class GridProperties
{
    private const string TemplateSyntax = "none | [<track-size> | repeat(<integer> | auto-fill | auto-fit, <track-size>+)]+, "
        + "where <track-size> is " + TrackSyntax;

    private const string TrackSyntax = "<length> | <percentage> | <number>fr | auto | min-content | max-content | minmax(<min>, <max>)";

    private const string LineSyntax = "auto | <integer> | span <integer>";

    private static readonly Keywords<Align> Positions = new(
        ("normal", Align.Normal), ("start", Align.Start), ("end", Align.End), ("flex-start", Align.Start), ("flex-end", Align.End),
        ("center", Align.Center), ("stretch", Align.Stretch), ("baseline", Align.Baseline));

    private static readonly Keywords<Align> SelfPositions = new(
        ("auto", Align.Auto), ("normal", Align.Normal), ("start", Align.Start), ("end", Align.End), ("flex-start", Align.Start), ("flex-end", Align.End),
        ("center", Align.Center), ("stretch", Align.Stretch), ("baseline", Align.Baseline));

    private static readonly LonghandHandler TemplateColumns = Template("grid-template-columns", s => s.GridTemplateColumns, (s, v) => s.GridTemplateColumns = v,
        "The columns of a grid from left to right; repeat(auto-fill, ...) makes as many as fit.", "grid-template-columns: repeat(auto-fill, minmax(96px, 1fr))");

    private static readonly LonghandHandler TemplateRows = Template("grid-template-rows", s => s.GridTemplateRows, (s, v) => s.GridTemplateRows = v,
        "The rows of a grid from top to bottom; further rows get the size in grid-auto-rows.", "grid-template-rows: auto 1fr auto");

    private static readonly LonghandHandler TemplateAreas = new Longhand<GridAreas>("grid-template-areas", s => s.GridTemplateAreas, (s, v) => s.GridTemplateAreas = v, TryParseAreas)
    {
        Initial = "none", Affects = DirtyKind.Layout, Syntax = "none | <string>+",
        Description = "Names the cells of a grid row by row, so children can name their area.", Example = "grid-template-areas: \"nav nav\" \"side main\"",
    };

    private static readonly LonghandHandler GridArea = new Longhand<string>("grid-area", s => s.GridArea, (s, v) => s.GridArea = v, TryParseAreaName)
    {
        Initial = "auto", Affects = DirtyKind.Layout, Syntax = "<custom-ident> | auto",
        Description = "The named area of its grid this child goes in.", Example = "grid-area: main",
    };

    private static bool TryParseAreas(string text, in ValueContext context, out GridAreas value) => GridAreas.TryParse(text, out value);

    private static bool TryParseAreaName(string text, in ValueContext context, out string value)
    {
        value = "";
        string name = text.Trim();
        if (name.Equals("auto", StringComparison.OrdinalIgnoreCase)) return true;
        if (name.Length == 0 || name.Contains(' ', StringComparison.Ordinal) || name.Contains('\t', StringComparison.Ordinal) || name.Contains('"', StringComparison.Ordinal) || name.Contains('\'', StringComparison.Ordinal)) return false;
        if (!char.IsLetter(name[0]) && name[0] != '_') return false;
        foreach (char c in name)
            if (!char.IsLetterOrDigit(c) && c is not ('-' or '_')) return false;
        value = name;
        return true;
    }

    private static readonly LonghandHandler AutoColumns = Tracks("grid-auto-columns", s => s.GridAutoColumns, (s, v) => s.GridAutoColumns = v,
        "The size of columns that grid-template-columns does not mention.", "grid-auto-columns: 120px");

    private static readonly LonghandHandler AutoRows = Tracks("grid-auto-rows", s => s.GridAutoRows, (s, v) => s.GridAutoRows = v,
        "The size of rows that grid-template-rows does not mention.", "grid-auto-rows: 96px");

    private static readonly LonghandHandler AutoFlow = new Longhand<GridAutoFlow>("grid-auto-flow", s => s.GridAutoFlow, (s, v) => s.GridAutoFlow = v, TryAutoFlow)
    {
        Initial = "row", Affects = DirtyKind.Layout, Syntax = "[row | column] || dense",
        Description = "Whether children without a place fill row by row or column by column; dense also fills holes left earlier.", Example = "grid-auto-flow: row dense",
    };

    private static readonly LonghandHandler ColumnStart = Edge("grid-column-start", s => s.GridColumnStart, (s, v) => s.GridColumnStart = v,
        "The column line where a child of a grid starts; -1 is the last line.", "grid-column-start: 2");

    private static readonly LonghandHandler ColumnEnd = Edge("grid-column-end", s => s.GridColumnEnd, (s, v) => s.GridColumnEnd = v,
        "The column line where a child of a grid ends, or how many columns it takes.", "grid-column-end: span 2");

    private static readonly LonghandHandler RowStart = Edge("grid-row-start", s => s.GridRowStart, (s, v) => s.GridRowStart = v,
        "The row line where a child of a grid starts; -1 is the last line.", "grid-row-start: 1");

    private static readonly LonghandHandler RowEnd = Edge("grid-row-end", s => s.GridRowEnd, (s, v) => s.GridRowEnd = v,
        "The row line where a child of a grid ends, or how many rows it takes.", "grid-row-end: -1");

    private static readonly LonghandHandler JustifyItems = new Longhand<Align>("justify-items", s => s.JustifyItems, (s, v) => s.JustifyItems = v, Positions.TryParse)
    {
        Initial = "normal", Affects = DirtyKind.Layout, Syntax = Positions.Syntax,
        Description = "Where the children of a grid stand in the width of their cells; no effect in a flex container.", Example = "justify-items: center",
    };

    private static readonly LonghandHandler JustifySelf = new Longhand<Align>("justify-self", s => s.JustifySelf, (s, v) => s.JustifySelf = v, SelfPositions.TryParse)
    {
        Initial = "auto", Affects = DirtyKind.Layout, Syntax = SelfPositions.Syntax,
        Description = "The justify-items of the grid, overridden for this child.", Example = "justify-self: end",
    };

    /// <summary>All grid longhands plus the grid-column, grid-row, place-items and place-self shorthands.</summary>
    public static PropertyHandler[] All { get; } =
    [
        TemplateColumns, TemplateRows, TemplateAreas, GridArea, AutoColumns, AutoRows, AutoFlow, ColumnStart, ColumnEnd, RowStart, RowEnd, JustifyItems, JustifySelf,
        new CustomShorthand("grid-column", (ComputedStyle s, string v, in ValueContext c) => TryEdges(s, v, c, ColumnStart, ColumnEnd), ColumnStart, ColumnEnd)
        {
            Syntax = "<grid-line> [/ <grid-line>]?, where <grid-line> is " + LineSyntax,
            Description = "From which to which column line a child of a grid reaches.", Example = "grid-column: 1 / span 2",
        },
        new CustomShorthand("grid-row", (ComputedStyle s, string v, in ValueContext c) => TryEdges(s, v, c, RowStart, RowEnd), RowStart, RowEnd)
        {
            Syntax = "<grid-line> [/ <grid-line>]?, where <grid-line> is " + LineSyntax,
            Description = "From which to which row line a child of a grid reaches.", Example = "grid-row: 2 / 4",
        },
        new PairShorthand("place-items", FlexProperties.AlignItems, JustifyItems)
        {
            Syntax = "<align-items> <justify-items>?",
            Description = "align-items and justify-items in one.", Example = "place-items: center",
        },
        new PairShorthand("place-self", FlexProperties.AlignSelf, JustifySelf)
        {
            Syntax = "<align-self> <justify-self>?",
            Description = "align-self and justify-self in one.", Example = "place-self: end center",
        },
    ];

    private static Longhand<GridTemplate> Template(string name, Func<ComputedStyle, GridTemplate> get, Action<ComputedStyle, GridTemplate> set, string description, string example)
        => new(name, get, set, GridParser.Template)
        {
            Initial = "none", Affects = DirtyKind.Layout, Syntax = TemplateSyntax, Description = description, Example = example,
        };

    private static Longhand<ImmutableArray<GridTrackSize>> Tracks(
        string name, Func<ComputedStyle, ImmutableArray<GridTrackSize>> get, Action<ComputedStyle, ImmutableArray<GridTrackSize>> set, string description, string example)
        => new(name, get, set, GridParser.Tracks)
        {
            Initial = "auto", Affects = DirtyKind.Layout, Syntax = "<track-size>+, where <track-size> is " + TrackSyntax,
            Comparer = new ListComparer<GridTrackSize>(static (a, b) => a == b), Description = description, Example = example,
        };

    private static Longhand<GridLine> Edge(string name, Func<ComputedStyle, GridLine> get, Action<ComputedStyle, GridLine> set, string description, string example)
        => new(name, get, set, GridParser.Line)
        {
            Initial = "auto", Affects = DirtyKind.Layout, Syntax = LineSyntax, Description = description, Example = example,
        };

    /// <summary>A direction, dense, or both in any order.</summary>
    private static bool TryAutoFlow(string text, in ValueContext context, out GridAutoFlow value)
    {
        value = GridAutoFlow.Row;
        string[] tokens = TopLevelSplit.Tokens(text);
        if (tokens.Length is 0 or > 2) return false;
        int directions = 0, dense = 0;
        bool column = false;
        foreach (string token in tokens)
        {
            if (Parse.IsKeyword(token, "dense")) dense++;
            else if (Parse.IsKeyword(token, "row") || Parse.IsKeyword(token, "column")) directions++;
            else return false;
            column |= Parse.IsKeyword(token, "column");
        }
        value = dense > 0 ? (column ? GridAutoFlow.ColumnDense : GridAutoFlow.RowDense) : (column ? GridAutoFlow.Column : GridAutoFlow.Row);
        return directions <= 1 && dense <= 1;
    }

    /// <summary>One or two edges around a slash; an edge that is left out is automatic.</summary>
    private static bool TryEdges(ComputedStyle target, string value, in ValueContext context, LonghandHandler start, LonghandHandler end)
    {
        if (!TopLevelSplit.TrySplit(value, '/', out string[] parts) || parts.Length > 2) return false;
        return start.TryApply(target, parts[0], context) && end.TryApply(target, parts.Length == 2 ? parts[1] : "auto", context);
    }
}
