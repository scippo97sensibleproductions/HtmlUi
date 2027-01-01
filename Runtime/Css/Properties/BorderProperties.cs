#nullable enable
using System;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Borders, corners and outline.</summary>
internal static class BorderProperties
{
    private const string LineSyntax = "<length> | thin | medium | thick || none | hidden | solid | dashed | dotted | double || <color>";

    private static readonly Keywords<BorderStyle> LineStyles = new(
        ("none", BorderStyle.None), ("hidden", BorderStyle.None), ("solid", BorderStyle.Solid),
        ("dashed", BorderStyle.Dashed), ("dotted", BorderStyle.Dotted), ("double", BorderStyle.DoubleLine));

    private static readonly LonghandHandler[] Widths = SideLonghands.Of(s => s.BorderWidth, (s, v) => s.BorderWidth = v,
        static (side, get, set) => new Longhand<float>($"border-{side}-width", get, set, TryParseWidth)
        {
            Initial = "medium", Affects = DirtyKind.Layout, Syntax = "<length> | thin | medium | thick", Mix = Mix.PositiveFloat,
            Description = $"The thickness of the {side} border; it needs a border style to show.", Example = $"border-{side}-width: 2px",
        });

    private static readonly LonghandHandler[] Styles = SideLonghands.Of(s => s.BorderStyle, (s, v) => s.BorderStyle = v,
        static (side, get, set) => new Longhand<BorderStyle>($"border-{side}-style", get, set, LineStyles.TryParse)
        {
            Initial = "none", Affects = DirtyKind.Layout, Syntax = LineStyles.Syntax,
            Description = $"Whether there is a {side} border.", Example = $"border-{side}-style: solid",
        });

    private static readonly LonghandHandler[] Colors = SideLonghands.Of(s => s.BorderColor, (s, v) => s.BorderColor = v,
        static (side, get, set) => new Longhand<Color4>($"border-{side}-color", get, set, Parse.Color)
        {
            Initial = "currentcolor", Affects = DirtyKind.Paint, Syntax = "<color>", Mix = Mix.Color,
            Description = $"The colour of the {side} border; without it the text colour.", Example = $"border-{side}-color: blue",
        });

    private static readonly LonghandHandler TopLeft = Corner("top-left", s => s.BorderRadius.TopLeft, (s, v) => s.BorderRadius = s.BorderRadius with { TopLeft = v });
    private static readonly LonghandHandler TopRight = Corner("top-right", s => s.BorderRadius.TopRight, (s, v) => s.BorderRadius = s.BorderRadius with { TopRight = v });
    private static readonly LonghandHandler BottomRight = Corner("bottom-right", s => s.BorderRadius.BottomRight, (s, v) => s.BorderRadius = s.BorderRadius with { BottomRight = v });
    private static readonly LonghandHandler BottomLeft = Corner("bottom-left", s => s.BorderRadius.BottomLeft, (s, v) => s.BorderRadius = s.BorderRadius with { BottomLeft = v });

    private static readonly LonghandHandler OutlineWidth = new Longhand<float>("outline-width", s => s.OutlineWidth, (s, v) => s.OutlineWidth = v, TryParseWidth)
    {
        Initial = "medium", Affects = DirtyKind.Paint, Syntax = "<length> | thin | medium | thick", Mix = Mix.PositiveFloat,
        Description = "The thickness of the frame around the outside of the box; it needs an outline style to show.", Example = "outline-width: 2px",
    };

    private static readonly LonghandHandler OutlineStyle = new Longhand<BorderStyle>("outline-style", s => s.OutlineStyle, (s, v) => s.OutlineStyle = v, LineStyles.TryParse)
    {
        Initial = "none", Affects = DirtyKind.Paint, Syntax = LineStyles.Syntax,
        Description = "Whether there is a frame around the outside of the box; it takes no space.", Example = "outline-style: solid",
    };

    private static readonly LonghandHandler OutlineColor = new Longhand<Color4>("outline-color", s => s.OutlineColor, (s, v) => s.OutlineColor = v, Parse.Color)
    {
        Initial = "currentcolor", Affects = DirtyKind.Paint, Syntax = "<color>", Mix = Mix.Color,
        Description = "The colour of the frame around the outside of the box.", Example = "outline-color: blue",
    };

    private static readonly LonghandHandler OutlineOffset = new Longhand<float>("outline-offset", s => s.OutlineOffset, (s, v) => s.OutlineOffset = v, Parse.Pixels)
    {
        Initial = "0", Affects = DirtyKind.Paint, Syntax = "<length>", Mix = Mix.Float,
        Description = "The gap between the box and its outline; negative values move the outline inside.", Example = "outline-offset: -2px",
    };

    /// <summary>The border-width shorthand over the four side widths.</summary>
    private static readonly PropertyHandler AllWidths = new SidesShorthand("border-width", Widths[0], Widths[1], Widths[2], Widths[3])
    {
        Syntax = "[<length> | thin | medium | thick]{1,4}",
        Description = "The thickness of all four borders.", Example = "border-width: 1px 2px",
    };

    /// <summary>The border-style shorthand over the four side styles.</summary>
    private static readonly PropertyHandler AllStyles = new SidesShorthand("border-style", Styles[0], Styles[1], Styles[2], Styles[3])
    {
        Syntax = "[none | hidden | solid]{1,4}",
        Description = "Which of the four borders there are.", Example = "border-style: solid none",
    };

    /// <summary>The border-color shorthand over the four side colours.</summary>
    private static readonly PropertyHandler AllColors = new SidesShorthand("border-color", Colors[0], Colors[1], Colors[2], Colors[3])
    {
        Syntax = "<color>{1,4}",
        Description = "The colour of all four borders.", Example = "border-color: blue lime",
    };

    /// <summary>All border and outline longhands, side shorthands, and the <c>border</c>/<c>outline</c> shorthands.</summary>
    public static PropertyHandler[] All { get; } =
    [
        .. Widths, .. Styles, .. Colors, TopLeft, TopRight, BottomRight, BottomLeft,
        OutlineWidth, OutlineStyle, OutlineColor, OutlineOffset,
        AllWidths, AllStyles, AllColors,
        new SidesShorthand("border-radius", TopLeft, TopRight, BottomRight, BottomLeft)
        {
            Syntax = "[<length> | <percentage>]{1,4}",
            Description = "How round the four corners are.", Example = "border-radius: 6px 12px",
        },
        Side("top", 0), Side("right", 1), Side("bottom", 2), Side("left", 3),
        new AnyOrderShorthand("border", [AllWidths, AllStyles, AllColors], [.. Widths, .. Styles, .. Colors, .. BorderImageProperties.Longhands])
        {
            Syntax = LineSyntax,
            Description = "Thickness, style and colour of all four borders.", Example = "border: 2px solid blue",
        },
        new AnyOrderShorthand("outline", [OutlineWidth, OutlineStyle, OutlineColor], [OutlineWidth, OutlineStyle, OutlineColor])
        {
            Syntax = LineSyntax,
            Description = "Thickness, style and colour of the frame around the outside of the box.", Example = "outline: 2px solid blue",
        },
        .. BorderImageProperties.All,
    ];

    /// <summary>Builds one corner-radius longhand.</summary>
    private static Longhand<Length> Corner(string corner, Func<ComputedStyle, Length> get, Action<ComputedStyle, Length> set)
        => new Longhand<Length>($"border-{corner}-radius", get, set, Parse.PositiveLength)
        {
            Initial = "0", Affects = DirtyKind.Paint, Syntax = "<length> | <percentage>", Mix = Mix.Length,
            Description = $"How round the {corner} corner is.", Example = $"border-{corner}-radius: 6px",
        };

    /// <summary>Builds the <c>border-&lt;side&gt;</c> shorthand from that side's three longhands.</summary>
    private static AnyOrderShorthand Side(string side, int index)
    {
        LonghandHandler[] parts = [Widths[index], Styles[index], Colors[index]];
        return new AnyOrderShorthand($"border-{side}", parts, parts)
        {
            Syntax = LineSyntax,
            Description = $"Thickness, style and colour of the {side} border.", Example = $"border-{side}: 2px solid blue",
        };
    }

    /// <summary>A border width: thin/medium/thick keywords or a non-negative pixel length.</summary>
    private static bool TryParseWidth(string text, in ValueContext context, out float value)
    {
        value = Parse.IsKeyword(text, "thin") ? 1f : Parse.IsKeyword(text, "medium") ? ComputedStyle.MediumBorder : Parse.IsKeyword(text, "thick") ? 5f : 0f;
        return value > 0f || Parse.Pixels(text, context, out value) && value >= 0f;
    }
}
