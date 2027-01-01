#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;
using HtmlUi.Text;

namespace HtmlUi.Cli;

/// <summary>Opt-in page lints behind check --lint: things that render, just badly.</summary>
internal static class LintChecks
{
    /// <summary>Runs the named lints (or every one for "all") into the page diagnostics.</summary>
    public static void Run(UiPage page, IReadOnlyList<string> names, string source)
    {
        bool all = false;
        foreach (string name in names) all |= name == "all";
        if (all || names.Contains("clip")) Clip(page, source);
        if (all || names.Contains("contrast")) Contrast(page, source);
        if (all || names.Contains("glyph")) Glyph(page, source);
        if (all || names.Contains("thrash")) Thrash(page, source);
        if (all || names.Contains("reachability")) Reachability(page, source);
    }

    /// <summary>Content wider or taller than its box while overflow is visible spills instead of scrolling.</summary>
    private static void Clip(UiPage page, string source)
    {
        if (page.RootBox is not { } root) return;
        var pending = new Stack<LayoutBox>();
        pending.Push(root);
        while (pending.TryPop(out LayoutBox? popped) && popped is { } box)
        {
            foreach (LayoutBox child in box.Children) pending.Push(child);
            if (box.Element is not { } element || ElementStyles.Find(element)?.Main is not { } style) continue;
            float innerW = box.Width - box.Border.Left - box.Border.Right;
            float innerH = box.Height - box.Border.Top - box.Border.Bottom;
            if (style.OverflowX == Overflow.Visible && box.ScrollWidth > innerW + 0.5f)
                Warn(page, "LINT001", $"content overflows horizontally ({box.ScrollWidth.ToString("0.#", CultureInfo.InvariantCulture)}px in {innerW.ToString("0.#", CultureInfo.InvariantCulture)}px) with overflow: visible", source, element);
            if (style.OverflowY == Overflow.Visible && box.ScrollHeight > innerH + 0.5f)
                Warn(page, "LINT001", $"content overflows vertically ({box.ScrollHeight.ToString("0.#", CultureInfo.InvariantCulture)}px in {innerH.ToString("0.#", CultureInfo.InvariantCulture)}px) with overflow: visible", source, element);
        }
    }

    /// <summary>Text whose colour is too close to the solid colours behind it.</summary>
    private static void Contrast(UiPage page, string source)
    {
        foreach (Element element in page.Document.Elements)
        {
            if (ElementStyles.Find(element)?.Main is not { } style) continue;
            if (!HasDirectText(element)) continue;
            if (!TryBackground(element, style, out Color4 background)) continue;
            Color4 foreground = Over(style.Color, background, OpacityOf(element));
            double ratio = Ratio(Luminance(foreground), Luminance(background));
            double needed = style.FontSize >= 24f || style.FontSize >= 18.66f && style.FontWeight >= 700 ? 3.0 : 4.5;
            if (ratio < needed)
                Warn(page, "LINT002", $"text contrast {ratio.ToString("0.##", CultureInfo.InvariantCulture)} is below {needed.ToString("0.#", CultureInfo.InvariantCulture)}", source, element);
        }
    }

    /// <summary>Characters no face in the chosen chain can draw (they show as boxes).</summary>
    private static void Glyph(UiPage page, string source)
    {
        foreach (Element element in page.Document.Elements)
        {
            if (ElementStyles.Find(element)?.Main is not { } style) continue;
            FontChain? chain = page.Fonts.Match(style.FontFamily, style.FontWeight, style.Italic);
            if (chain == null) continue;
            var seen = new HashSet<int>();
            foreach (string text in DirectTexts(element))
            {
                foreach (Rune rune in text.EnumerateRunes())
                {
                    if (!seen.Add(rune.Value) || rune.Value < 0x20 || Rune.IsWhiteSpace(rune)) continue;
                    if (chain.Find(rune.Value).Glyph == 0)
                        Warn(page, "LINT003", $"no font has the character '{rune}' (U+{rune.Value:X4})", source, element);
                }
            }
        }
    }

    /// <summary>Animations and transitions of layout properties redo layout every frame; transform and opacity do not.</summary>
    private static void Thrash(UiPage page, string source)
    {
        foreach (Element element in page.Document.Elements)
        {
            if (ElementStyles.Find(element) is not { } styles) continue;
            var layoutProperties = new List<string>();
            foreach (AnimatedStyle slot in new[] { styles.MainSlot.Style, styles.BeforeSlot.Style, styles.AfterSlot.Style })
            {
                foreach (LonghandHandler property in slot.Moving)
                    if ((property.Affects & DirtyKind.Layout) != 0 && !layoutProperties.Contains(property.Name)) layoutProperties.Add(property.Name);
            }
            if (layoutProperties.Count > 0)
                Warn(page, "LINT004", $"animating layout properties ({string.Join(", ", layoutProperties)}) redoes layout every frame; use transform or opacity", source, element);
        }
    }

    /// <summary>Controls that look clickable but neither Tab nor the gamepad can reach.</summary>
    private static void Reachability(UiPage page, string source)
    {
        foreach (Element element in page.Document.Elements)
        {
            if (!FocusRules.IsFocusTarget(element) || FocusRules.CanNavigateTo(element)) continue;
            string reason = element.HasAttribute("disabled") ? "it is disabled"
                : FocusRules.TabIndexOf(element) is < 0 ? "tabindex is negative"
                : ElementStyles.Find(element)?.IsRendered != true ? "it is not rendered"
                : "keyboard and gamepad cannot reach it";
            Warn(page, "LINT005", "this control cannot be reached by Tab or directional navigation: " + reason, source, element);
        }
    }

    private static void Warn(UiPage page, string code, string message, string source, Element element)
        => page.Diagnostics.Warn(code, message, "see htmlui check --lint", source, element.SourceLine, element.SourceColumn);

    private static bool HasDirectText(Element element)
    {
        foreach (string text in DirectTexts(element))
            if (text.Trim().Length > 0) return true;
        return false;
    }

    private static IEnumerable<string> DirectTexts(Element element)
    {
        foreach (Node child in element.Children)
            if (child is TextNode text && text.Data != null) yield return text.Data;
    }

    /// <summary>The solid colour behind an element (its own and its ancestors'), or false over images and gradients.</summary>
    private static bool TryBackground(Element element, ComputedStyle own, out Color4 background)
    {
        background = Color4.Transparent;
        var chain = new List<ComputedStyle>();
        for (Element? at = element; at != null; at = at.ParentElement)
        {
            if (ElementStyles.Find(at)?.Main is not { } style) continue;
            if (style.Backgrounds.Length > 0)
            {
                foreach (BackgroundLayer layer in style.Backgrounds)
                    if (layer.Image != null) { background = Color4.Transparent; return false; }
            }
            chain.Add(style);
        }
        for (int i = chain.Count - 1; i >= 0; i--) background = Over(chain[i].BackgroundColor, background, 1f);
        return background.A > 0.99f;
    }

    private static float OpacityOf(Element element)
    {
        float opacity = 1f;
        for (Element? at = element; at != null; at = at.ParentElement)
            if (ElementStyles.Find(at)?.Main is { } style) opacity *= style.Opacity;
        return opacity;
    }

    /// <summary>Composites a colour over another at the given extra opacity.</summary>
    private static Color4 Over(Color4 top, Color4 under, float opacity)
    {
        float a = Math.Clamp(top.A * opacity, 0f, 1f);
        return new Color4(top.R * a + under.R * (1f - a), top.G * a + under.G * (1f - a), top.B * a + under.B * (1f - a), a + under.A * (1f - a));
    }

    /// <summary>WCAG relative luminance of an opaque sRGB colour.</summary>
    private static double Luminance(Color4 color)
    {
        double Channel(float c) => c <= 0.03928f ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        return 0.2126 * Channel(color.R) + 0.7152 * Channel(color.G) + 0.0722 * Channel(color.B);
    }

    private static double Ratio(double a, double b)
    {
        double hi = Math.Max(a, b), lo = Math.Min(a, b);
        return (hi + 0.05) / (lo + 0.05);
    }
}
