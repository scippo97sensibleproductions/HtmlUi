#nullable enable
using System;
using System.Text;
using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Layout;

/// <summary>The text of a closed select: the chosen option, in a box that is as wide as the widest one, so that a choice never resizes the control.</summary>
internal static class SelectLabel
{
    /// <summary>Keeps the height of one line when there is no option to show.</summary>
    private const string EmptyLine = "\u00a0";

    /// <summary>The label and the arrow are always flex items, whichever display the page gives the select.</summary>
    public static Display DisplayOf(Display display) => display switch
    {
        Display.Inline or Display.InlineBlock or Display.InlineFlex => Display.InlineFlex,
        _ => Display.Flex,
    };

    /// <summary>Builds the label with the text of the chosen option in it.</summary>
    public static LayoutBox Build(Element select, ComputedStyle style, LayoutContext context)
    {
        var label = new LayoutBox
        {
            Kind = BoxKind.Anonymous,
            Element = select,
            Style = style.ForSelectLabel(),
            Display = Display.Block,
            FieldWidth = WidestOption(select, style, context),
            HasInlineContent = true,
        };
        string text = SelectControl.ChosenOf(select) is { } chosen ? SelectControl.TextOf(chosen) : "";
        var line = BoxTreeBuilder.TextBox(text.Length > 0 ? text : EmptyLine, select, style);
        line.Parent = label;
        label.ChildList.Add(line);
        return label;
    }

    /// <summary>Whole px, so that rounding never shortens the widest text.</summary>
    private static float WidestOption(Element select, ComputedStyle style, LayoutContext context)
    {
        var font = InlineFont.Of(style, context);
        float widest = 0f;
        foreach (var option in SelectControl.OptionsOf(select))
        {
            string text = InCase(SelectControl.TextOf(option), style.TextTransform);
            widest = Math.Max(widest, font.Shape(text, 0, text.Length, style).Width);
        }
        return MathF.Ceiling(BoxSizer.NonNegative(widest));
    }

    private static string InCase(string text, TextTransform transform)
    {
        if (transform == TextTransform.None) return text;
        var letters = new TextCase();
        var result = new StringBuilder(text.Length);
        foreach (char c in text) result.Append(letters.Next(c, transform));
        return result.ToString();
    }
}
