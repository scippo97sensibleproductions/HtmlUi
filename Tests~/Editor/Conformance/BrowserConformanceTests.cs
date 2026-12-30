using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Engine;
using HtmlUi.Layout;
using HtmlUi.Paint;
using HtmlUi.Tests.Engine;
using NUnit.Framework;

namespace HtmlUi.Tests.Conformance;

/// <summary>Pages look the same as in a browser: position and size of elements, text lines, colours and font sizes.</summary>
internal sealed class BrowserConformanceTests
{
    /// <summary>Browsers round glyph widths and line heights in places where HtmlUi keeps fractions.</summary>
    private const float Tolerance = 1f;

    /// <summary>All captured pages, one test case each.</summary>
    private static IEnumerable<string> Pages() => BrowserPage.Names();

    /// <summary>Lays the page out and compares bounds, font sizes, colours and lines with the browser capture.</summary>
    [TestCaseSource(nameof(Pages))]
    public void MatchesTheBrowser(string name)
    {
        var expected = new BrowserPage(name);
        var page = UiPage.Load("Conformance/Pages~/" + name + ".html", new FolderLoader(System.IO.Path.Combine(BrowserPage.Folder, "../..")), new NoImages());
        page.SetViewport(expected.Width, expected.Height);
        page.Update(0);

        var differences = new List<string>();
        CompareElements(page, expected, differences);
        CompareLines(page, expected, differences);
        foreach (var diagnostic in page.Diagnostics.Items) differences.Add(diagnostic.ToString());
        Assert.IsEmpty(differences, string.Join("; ", differences));
    }

    /// <summary>Appends a difference per element whose bounds/font-size/colour differ from the capture.</summary>
    private static void CompareElements(UiPage page, BrowserPage expected, List<string> differences)
    {
        var boxes = new List<(LayoutBox Box, PageRect Bounds)>();
        BoxBounds.Collect(PaintOrder.Of(page.RootBox), boxes);
        foreach (var (id, bounds, fontSize, color) in expected.Elements())
        {
            var element = page.Document.GetElementById(id);
            var style = ElementStyles.Of(element).Main;
            var actual = boxes.FirstOrDefault(b => b.Box == element.GetBox()).Bounds;
            if (IsFar(actual.X, bounds.X) || IsFar(actual.Y, bounds.Y) || IsFar(actual.Width, bounds.Width) || IsFar(actual.Height, bounds.Height))
                differences.Add($"#{id} is {Text(actual)}, browser {Text(bounds)}");
            if (Math.Abs(style.FontSize - fontSize) > 0.01f) differences.Add($"#{id} font-size {style.FontSize}, browser {fontSize}");
            if (Text(style.Color) != color) differences.Add($"#{id} color {Text(style.Color)}, browser {color}");
        }
    }

    /// <summary>Appends a difference per element whose text lines start/end elsewhere.</summary>
    private static void CompareLines(UiPage page, BrowserPage expected, List<string> differences)
    {
        foreach (var (id, lines) in expected.Lines())
        {
            var actual = LinesOf(page.Document.GetElementById(id).GetBox());
            if (actual.Count == lines.Count && actual.Zip(lines, (a, b) => IsFar(a.Start, b.X) || IsFar(a.Width, b.Width)).All(far => !far)) continue;
            string ours = string.Join(" ", actual.Select(l => Text(l.Start) + "+" + Text(l.Width)));
            string browser = string.Join(" ", lines.Select(l => Text(l.X) + "+" + Text(l.Width)));
            differences.Add($"#{id} lines [{ours}], browser [{browser}]");
        }
    }

    /// <summary>Start and width of the text lines in a box, from top to bottom.</summary>
    private static List<(float Start, float Width)> LinesOf(LayoutBox root)
    {
        var parts = new List<(float Baseline, float Left, float Right)>();
        var (x, y) = (0f, 0f);
        for (var box = root; box != null; box = box.Parent) (x, y) = (x + box.X, y + box.Y);
        Collect(root, x, y, parts);
        return [.. parts.GroupBy(p => MathF.Round(p.Baseline)).OrderBy(line => line.Key).Select(line => (line.Min(p => p.Left), line.Max(p => p.Right) - line.Min(p => p.Left)))];
    }

    private static void Collect(LayoutBox box, float x, float y, List<(float, float, float)> parts)
    {
        foreach (var fragment in box.Fragments) parts.Add((y + fragment.BaselineY, x + fragment.X, x + fragment.X + fragment.Width));
        foreach (var child in box.Children) Collect(child, x + child.X, y + child.Y, parts);
    }

    private static bool IsFar(float a, float b) => !(Math.Abs(a - b) <= Tolerance);

    /// <summary>Invariant short number formatting for difference messages.</summary>
    private static string Text(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);

    /// <summary>"x,y wxh" rectangle formatting.</summary>
    private static string Text(PageRect r) => string.Create(CultureInfo.InvariantCulture, $"{r.X:0.#},{r.Y:0.#} {r.Width:0.#}x{r.Height:0.#}");

    /// <summary>CSS rgb()/rgba() formatting as browsers report colours.</summary>
    private static string Text(Color4 c)
    {
        string rgb = FormattableString.Invariant($"{MathF.Round(c.R * 255f)}, {MathF.Round(c.G * 255f)}, {MathF.Round(c.B * 255f)}");
        return c.A >= 1f ? $"rgb({rgb})" : FormattableString.Invariant($"rgba({rgb}, {c.A:0.###})");
    }
}
