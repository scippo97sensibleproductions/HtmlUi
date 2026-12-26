using System;
using System.IO;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Layout;
using HtmlUi.Text;

namespace HtmlUi.Tests.Layout;

/// <summary>Builds layout boxes by hand, for tests of one formatting context without a document.</summary>
internal static class TestBoxes
{
    /// <summary>Document that owns all test boxes.</summary>
    private static readonly Document Owner = new();

    /// <summary>A context with Roboto Condensed Regular for every family and an 800x600 viewport.</summary>
    public static LayoutContext Context()
    {
        var fonts = new FontLibrary();
        fonts.Register("sans-serif", 400, false,
            FontFace.Load(File.ReadAllBytes(TestPaths.Font("RobotoCondensed-Regular.ttf")), "Roboto Condensed"));
        return new LayoutContext { Fonts = fonts, ViewportWidth = 800f, ViewportHeight = 600f };
    }

    /// <summary>An element box with its children attached and HasInlineContent filled in.</summary>
    public static LayoutBox Box(Display display, Action<ComputedStyle> style = null, params LayoutBox[] children)
    {
        var computed = new ComputedStyle { Display = display };
        style?.Invoke(computed);
        var box = new LayoutBox { Kind = BoxKind.Element, Element = Owner.CreateElement("div"), Style = computed, Display = display };
        bool inline = false;
        foreach (LayoutBox child in children)
        {
            child.Parent = box;
            if (child.Kind == BoxKind.Text) { child.Element = box.Element; child.Style = computed; }
            inline |= child.IsInlineLevel && !child.IsOutOfFlow;
            box.ChildList.Add(child);
        }
        box.HasInlineContent = inline;
        return box;
    }

    /// <summary>A text box; it takes the style of the box it is added to.</summary>
    public static LayoutBox Text(string text) => new() { Kind = BoxKind.Text, Style = new ComputedStyle(), Text = text };
}
