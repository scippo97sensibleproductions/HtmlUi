#nullable enable
using System;
using System.Globalization;
using System.IO;
using System.Text;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;

namespace HtmlUi.Cli;

/// <summary>Answers "why does this rule win?" and "why didn't that click land?" for one element, browser-devtools style.</summary>
internal static class InspectCommand
{
    /// <summary>Loads the page with the cascade trace on and describes the --selector or --at target (else the body).</summary>
    public static int Run(CommandLine line)
    {
        string cwd = Directory.GetCurrentDirectory();
        string pagePath = Program.PageRelativePath(cwd, line.Page, line.Root, out string root);
        var loader = new FolderLoader(root);
        UiPage page = UiPage.Load(pagePath, loader, new FolderImages(loader));
        if (line.States.HasAny && !line.States.Apply(page.Document, out string stateError))
        {
            Console.Error.WriteLine(stateError);
            return 1;
        }
        page.SetViewport(line.Width, line.Height);
        page.CascadeTrace = new CascadeTrace();
        page.Update(line.Time);
        Element? target = FindTarget(page, line);
        if (target == null)
        {
            Console.Error.WriteLine(line.At != null ? "nothing is hit at that point" : $"no element matches \"{line.Selector}\"");
            return 1;
        }
        string text = Describe(page, target);
        if (line.Format == "json")
        {
            Console.Out.WriteLine(ToJson(page, target));
        }
        else Console.Out.Write(text);
        return 0;
    }

    private static Element? FindTarget(UiPage page, CommandLine line)
    {
        if (line.At is { } at) return page.HitTest((float)at.X, (float)at.Y);
        if (line.Selector.Length > 0) return page.Document.QuerySelector(line.Selector);
        return page.Document.Body ?? page.Document.Root;
    }

    private static string Describe(UiPage page, Element target)
    {
        var sb = new StringBuilder();
        sb.AppendLine(CultureInfo.InvariantCulture, $"<{target.TagName}{IdSuffix(target)}> at {target.SourceLine}:{target.SourceColumn}");
        if (target.GetBox() is { } box)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"box x={Num(box.X)} y={Num(box.Y)} w={Num(box.Width)} h={Num(box.Height)} scroll={Num(box.ScrollWidth)}x{Num(box.ScrollHeight)} scrollPos={Num(box.ScrollX)},{Num(box.ScrollY)}");
            sb.AppendLine(CultureInfo.InvariantCulture, $"margin={Edges(box.Margin)} border={Edges(box.Border)} padding={Edges(box.Padding)}");
        }
        else sb.AppendLine("box none (not laid out)");
        if (ElementStyles.Find(target)?.Main is { } style)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"display={style.Display} position={style.Position} color={Hex(style.Color)} background={Hex(style.BackgroundColor)}");
            sb.AppendLine(CultureInfo.InvariantCulture, $"font={style.FontSize:0.#}px/{style.FontWeight} family={string.Join(",", style.FontFamily)} overflow={style.OverflowX}/{style.OverflowY} opacity={style.Opacity:0.##}");
        }
        var trace = page.CascadeTrace;
        if (trace != null)
        {
            bool any = false;
            foreach (CascadeTraceEntry entry in trace.Entries)
            {
                if (!ReferenceEquals(entry.Element, target)) continue;
                any = true;
                sb.AppendLine(entry.Pseudo.Length > 0 ? $"::{entry.Pseudo} matched:" : "matched:");
                foreach (string line2 in entry.Matched) sb.AppendLine("  " + line2);
                sb.AppendLine("winners:");
                foreach (string line2 in entry.Winners) sb.AppendLine("  " + line2);
                if (entry.Variables.Count > 0)
                {
                    sb.AppendLine("variables:");
                    foreach (string line2 in entry.Variables) sb.AppendLine("  " + line2);
                }
            }
            if (!any) sb.AppendLine("no cascade trace for this element (it was never restyled)");
        }
        return sb.ToString();
    }

    private static string ToJson(UiPage page, Element target)
    {
        var sb = new StringBuilder();
        sb.Append("{\"tag\":").Append(DiagnosticFormat.Quote(target.TagName));
        sb.Append(",\"id\":").Append(DiagnosticFormat.Quote(target.GetAttribute("id") ?? ""));
        sb.Append(",\"line\":").Append(target.SourceLine.ToString(CultureInfo.InvariantCulture));
        sb.Append(",\"column\":").Append(target.SourceColumn.ToString(CultureInfo.InvariantCulture));
        if (target.GetBox() is { } box)
        {
            sb.Append(",\"box\":{\"x\":").Append(Num(box.X)).Append(",\"y\":").Append(Num(box.Y))
                .Append(",\"width\":").Append(Num(box.Width)).Append(",\"height\":").Append(Num(box.Height)).Append('}');
        }
        if (ElementStyles.Find(target)?.Main is { } style)
        {
            sb.Append(",\"style\":{\"display\":").Append(DiagnosticFormat.Quote(style.Display.ToString()))
                .Append(",\"color\":").Append(DiagnosticFormat.Quote(Hex(style.Color)))
                .Append(",\"background\":").Append(DiagnosticFormat.Quote(Hex(style.BackgroundColor))).Append('}');
        }
        sb.Append(",\"trace\":[");
        bool first = true;
        if (page.CascadeTrace != null)
        {
            foreach (CascadeTraceEntry entry in page.CascadeTrace.Entries)
            {
                if (!ReferenceEquals(entry.Element, target)) continue;
                if (!first) sb.Append(',');
                first = false;
                sb.Append("{\"pseudo\":").Append(DiagnosticFormat.Quote(entry.Pseudo))
                    .Append(",\"matched\":").Append(JsonArray(entry.Matched))
                    .Append(",\"winners\":").Append(JsonArray(entry.Winners))
                    .Append(",\"variables\":").Append(JsonArray(entry.Variables)).Append('}');
            }
        }
        sb.Append("]}");
        return sb.ToString();
    }

    private static string JsonArray(System.Collections.Generic.IReadOnlyList<string> items)
    {
        var sb = new StringBuilder("[");
        for (int i = 0; i < items.Count; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(DiagnosticFormat.Quote(items[i]));
        }
        return sb.Append(']').ToString();
    }

    private static string IdSuffix(Element element)
    {
        var sb = new StringBuilder();
        if (element.GetAttribute("id") is { Length: > 0 } id) sb.Append('#').Append(id);
        string classes = element.GetAttribute("class") ?? "";
        foreach (string name in classes.Split(' ', StringSplitOptions.RemoveEmptyEntries)) sb.Append('.').Append(name);
        return sb.ToString();
    }

    private static string Edges(Edges<float> edges)
        => $"{Num(edges.Left)},{Num(edges.Top)},{Num(edges.Right)},{Num(edges.Bottom)}";

    private static string Hex(Color4 c)
        => "#" + ((int)(c.R * 255f)).ToString("X2", CultureInfo.InvariantCulture)
           + ((int)(c.G * 255f)).ToString("X2", CultureInfo.InvariantCulture)
           + ((int)(c.B * 255f)).ToString("X2", CultureInfo.InvariantCulture);

    private static string Num(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);
}
