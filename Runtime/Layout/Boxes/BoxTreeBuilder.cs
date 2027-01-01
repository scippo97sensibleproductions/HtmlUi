#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Layout;

/// <summary>Turns a styled document tree into a box tree, using the boxes of unchanged elements again. It never mixes inline-level with block-level in-flow children.</summary>
internal sealed class BoxTreeBuilder
{
    /// <summary>Deepest element nest that still gets boxes; bounds the recursion to the parser's own limit.</summary>
    private const int MaxDomDepth = 512;

    private const float TextFieldWidth = 150f;
    private const float SliderWidth = 160f;

    private readonly LayoutContext context;
    private readonly LayoutConditions conditions;

    /// <summary>Creates a builder for one layout run under the given conditions.</summary>
    internal BoxTreeBuilder(LayoutContext context, LayoutConditions conditions)
    {
        this.context = context;
        this.conditions = conditions;
    }

    /// <summary>Builds the box for the root element, or null when it has no styles or is display none.</summary>
    internal LayoutBox? BuildRoot(Element root) => BuildElement(root, 0, blockify: true);

    /// <summary>Builds one element's box (reusing the old one when its origin still holds), recursing into children.</summary>
    private LayoutBox? BuildElement(Element element, int depth, bool blockify)
    {
        if (element == null || depth > MaxDomDepth) return null;
        if (ElementStyles.Find(element) is not { Main: not null } styles) return null;
        ComputedStyle style = styles.Main;
        if (style.Display == Display.None) return null;
        if (element.GetBox() is { Origin: { } origin } known && origin.IsStill(conditions, element.ContentVersion, depth))
        {
            known.Display = origin.OwnDisplay;
            return known;
        }

        var box = new LayoutBox
        {
            Kind = BoxKind.Element,
            Element = element,
            Style = style,
            Display = style.Display,
        };
        ApplyReplaced(element, box);
        box.FieldWidth = FormControls.IsTextField(element) ? TextFieldWidth : FormControls.IsRange(element) ? SliderWidth : null;
        if (FormControls.IsSelect(element)) box.Display = SelectLabel.DisplayOf(box.Display);
        if (blockify) box.Display = Blockify(box.Display);

        var raw = new List<LayoutBox>();
        LayoutBox? before = BuildPseudo(element, styles.Before, BoxKind.Before, depth);
        if (before != null) raw.Add(before);

        if (FormControls.IsInput(element) || FormControls.IsTextArea(element))
        {
            string? text = InputText(element);
            if (text.Length > 0)
            {
                // Placeholder text takes its ::placeholder style when the page gives one.
                ComputedStyle shown = FormControls.ShowsPlaceholder(element) && styles.Placeholder is { } placeholder ? placeholder : style;
                raw.Add(TextBox(text, element, shown));
            }
        }
        else if (FormControls.IsSelect(element))
        {
            // The options are in the list, which BuildPicker makes while it is open.
            raw.Add(SelectLabel.Build(element, style, context));
            if (BuildPseudo(element, styles.PickerIcon, BoxKind.PickerIcon, depth) is { } icon) raw.Add(icon);
        }
        else if (box.Replaced == null)
        {
            AddChildNodes(element, style, depth, raw);
        }

        LayoutBox? after = BuildPseudo(element, styles.After, BoxKind.After, depth);
        if (after != null) raw.Add(after);

        AssembleChildren(box, raw);
        box.Origin = new BoxOrigin(conditions, element.ContentVersion, depth, box.Display);
        return box;
    }

    /// <summary>The list of an open select with a box for each option; null while it is not shown. It has no parent box.</summary>
    internal LayoutBox? BuildPicker(Element select)
    {
        if (ElementStyles.Find(select) is not { IsPickerRendered: true, Picker: { } style } || select.GetBox()?.Origin is not { } origin) return null;
        var box = new LayoutBox { Kind = BoxKind.Picker, Element = select, Style = style, Display = Blockify(style.Display) };
        var raw = new List<LayoutBox>();
        AddChildNodes(select, style, origin.Depth, raw);
        AssembleChildren(box, raw);
        return box;
    }

    /// <summary>Boxes for the text and the elements directly inside an element.</summary>
    private void AddChildNodes(Element element, ComputedStyle style, int depth, List<LayoutBox> raw)
    {
        foreach (Node child in element.ChildList)
        {
            if (child is TextNode textNode)
            {
                string data = textNode.Data ?? "";
                if (data.Length > 0) raw.Add(TextBox(data, element, style));
            }
            else if (child is Element childElement)
            {
                LayoutBox? childBox = BuildElement(childElement, depth + 1, blockify: false);
                if (childBox != null) raw.Add(childBox);
            }
        }
    }

    /// <summary>Text an input shows: placeholder when empty, bullets for passwords, value for text/button kinds.</summary>
    private static string InputText(Element input)
    {
        if (FormControls.IsTextArea(input))
        {
            if (input.GetAttribute("value") == null && string.IsNullOrEmpty(input.TextContent) && input.GetAttribute("placeholder") is { Length: > 0 } hint) return hint;
            return FormControls.TextAreaValue(input);
        }
        if (FormControls.ShowsPlaceholder(input)) return input.GetAttribute("placeholder") ?? "";
        string value = input.GetAttribute("value") ?? "";
        if (FormControls.IsPassword(input)) return new string('\u2022', value.Length);
        return FormControls.IsTextField(input) || FormControls.IsButton(input) ? value : "";
    }

    /// <summary>A size-0 inline text box carrying its characters for inline layout.</summary>
    internal static LayoutBox TextBox(string data, Element element, ComputedStyle style) => new()
    {
        Kind = BoxKind.Text,
        Element = element,
        Style = style,
        Display = Display.Inline,
        Text = data,
    };

    /// <summary>Builds a ::before/::after box when the pseudo style has content; null otherwise.</summary>
    private static LayoutBox? BuildPseudo(Element element, ComputedStyle? style, BoxKind kind, int depth)
    {
        if (style == null || style.Content == null || style.Display == Display.None) return null;
        var box = new LayoutBox { Kind = kind, Element = element, Style = style, Display = style.Display };
        if (style.Content.Length > 0)
        {
            LayoutBox text = TextBox(style.Content, element, style);
            text.Parent = box;
            box.ChildList.Add(text);
        }
        box.HasInlineContent = box.ChildList.Count > 0;
        return box;
    }

    /// <summary>For svg: parses its shapes into a replaced box with the viewBox as natural size.</summary>
    private static void ApplySvg(Element element, LayoutBox box)
    {
        if (element.TagName != "svg") return;
        box.Svg = SvgPicture.Parse(element);
        if (box.Svg is { } picture)
        {
            float width = AttributePx(element.GetAttribute("width"), picture.ViewW);
            float height = AttributePx(element.GetAttribute("height"), picture.ViewH);
            box.Replaced = new ReplacedSize(width, height, picture.ViewW > 0f && picture.ViewH > 0f);
        }
        else box.Replaced = new ReplacedSize(300f, 150f, false);
    }

    /// <summary>For img: resolves src and natural size (300×150 CSS default) into a ReplacedSize.</summary>
    private void ApplyReplaced(Element element, LayoutBox box)
    {
        if (element.TagName == "svg") { ApplySvg(element, box); return; }
        if (element.TagName != "img") return;
        box.ImageSource = element.GetAttribute("src") is { Length: > 0 } src ? context.ResolveUrl(src) : null;
        float natW = 300f, natH = 150f;
        bool hasRatio = false;
        if (context.Images != null && box.ImageSource != null && context.Images.TryGetSize(box.ImageSource, out float w, out float h)
            && float.IsFinite(w) && float.IsFinite(h) && w > 0f && h > 0f)
        {
            natW = BoxSizer.Finite(w);
            natH = BoxSizer.Finite(h);
            hasRatio = true;
        }
        float width = AttributePx(element.GetAttribute("width"), natW);
        float height = AttributePx(element.GetAttribute("height"), natH);
        box.Replaced = new ReplacedSize(width, height, hasRatio);
    }

    /// <summary>HTML width/height attributes: plain numbers (optional px); percents fall back.</summary>
    private static float AttributePx(string? value, float fallback)
    {
        if (string.IsNullOrWhiteSpace(value)) return fallback;
        string text = value.Trim();
        if (text.EndsWith('%')) return fallback;
        if (text.EndsWith("px", StringComparison.OrdinalIgnoreCase)) text = text[..^2].Trim();
        return float.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float parsed)
            && float.IsFinite(parsed) && parsed > 0f
            ? BoxSizer.Finite(parsed)
            : fallback;
    }

    /// <summary>Blockifies a display value for out-of-flow boxes, flex and grid items and the root.</summary>
    internal static Display Blockify(Display display) => display switch
    {
        Display.Inline or Display.InlineBlock => Display.Block,
        Display.InlineFlex => Display.Flex,
        Display.InlineGrid => Display.Grid,
        _ => display,
    };

    /// <summary>Blockifies flex and grid items/out-of-flow children, then wraps inline runs in anonymous blocks.</summary>
    private static void AssembleChildren(LayoutBox box, List<LayoutBox> raw)
    {
        bool parentIsFlex = box.IsFlexContainer;
        foreach (LayoutBox child in raw)
        {
            if (child.IsOutOfFlow || parentIsFlex) child.Display = Blockify(child.Display);
        }

        PromoteInlineWithBlockChild(box, raw);
        bool isBlockContainer = parentIsFlex || box.Display is Display.Block or Display.InlineBlock;
        bool wrapRuns = isBlockContainer && HasInFlowBlockLevel(raw);
        if (!wrapRuns && !parentIsFlex)
        {
            foreach (LayoutBox child in raw) AddChild(box, child);
            Finish(box);
            return;
        }

        var run = new List<LayoutBox>();
        foreach (LayoutBox child in raw)
        {
            // An out-of-flow box between inline ones stays between them, because the tree order is the paint order.
            bool belongsToRun = child.IsOutOfFlow ? !parentIsFlex && !IsCollapsibleWhitespaceRun(run, box.Style) : child.IsInlineLevel;
            if (belongsToRun)
            {
                run.Add(child);
                continue;
            }
            FlushRun(box, run);
            run.Clear();
            AddChild(box, child);
        }
        FlushRun(box, run);
        Finish(box);
    }

    /// <summary>An inline element with an in-flow block child behaves as a block (browsers split it instead).</summary>
    private static void PromoteInlineWithBlockChild(LayoutBox box, List<LayoutBox> raw)
    {
        if (box.Display != Display.Inline) return;
        foreach (LayoutBox child in raw)
        {
            if (child.IsOutOfFlow) continue;
            if (!child.IsInlineLevel) { box.Display = Display.Block; return; }
        }
    }

    /// <summary>True when any in-flow child is block-level, so runs need wrapping.</summary>
    private static bool HasInFlowBlockLevel(List<LayoutBox> raw)
    {
        foreach (LayoutBox child in raw)
            if (!child.IsOutOfFlow && !child.IsInlineLevel) return true;
        return false;
    }

    /// <summary>Wraps one inline run in an anonymous block, unless it collapses away.</summary>
    private static void FlushRun(LayoutBox parent, List<LayoutBox> run)
    {
        if (run.Count == 0) return;
        if (IsCollapsibleWhitespaceRun(run, parent.Style)) return;
        LayoutBox wrapper = AnonymousBox(parent);
        foreach (LayoutBox child in run) AddChild(wrapper, child);
        Finish(wrapper);
        AddChild(parent, wrapper);
    }

    /// <summary>True when the run is only whitespace text that normal white-space processing drops.</summary>
    private static bool IsCollapsibleWhitespaceRun(List<LayoutBox> run, ComputedStyle style)
    {
        if (style.WhiteSpace is WhiteSpace.Pre or WhiteSpace.PreWrap or WhiteSpace.PreLine) return false;
        foreach (LayoutBox child in run)
        {
            if (child.Kind != BoxKind.Text) return false;
            if (!IsAllWhiteSpace(child.Text)) return false;
        }
        return true;
    }

    /// <summary>True when every character is CSS whitespace.</summary>
    private static bool IsAllWhiteSpace(string? text)
    {
        if (string.IsNullOrEmpty(text)) return true;
        foreach (char c in text) if (c is not (' ' or '\t' or '\n' or '\r' or '\f')) return false;
        return true;
    }

    /// <summary>Block wrapper for an inline run: inherited properties only.</summary>
    private static LayoutBox AnonymousBox(LayoutBox parent) => new()
    {
        Kind = BoxKind.Anonymous,
        Element = parent.Element,
        Style = parent.Style.ForAnonymousBlock(),
        Display = Display.Block,
    };

    /// <summary>Links a child under a parent at tree-build time.</summary>
    private static void AddChild(LayoutBox parent, LayoutBox child)
    {
        child.Parent = parent;
        parent.ChildList.Add(child);
    }

    /// <summary>Marks whether the box holds inline content (all in-flow children inline-level).</summary>
    private static void Finish(LayoutBox box)
    {
        bool inline = false;
        bool any = false;
        foreach (LayoutBox child in box.ChildList)
        {
            if (child.IsOutOfFlow) continue;
            any = true;
            if (child.IsInlineLevel) inline = true;
        }
        box.HasInlineContent = any && inline;
    }
}
