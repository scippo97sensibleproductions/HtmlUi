using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using HtmlUi.Paint;

namespace HtmlUi.Tests.Conformance;

/// <summary>A reference page and what a browser made of it; Tools~/capture-layout.ps1 writes the captures.</summary>
internal sealed class BrowserPage
{
    private readonly JsonElement capture;

    /// <summary>Loads the browser capture JSON for one page name.</summary>
    public BrowserPage(string name)
    {
        Name = name;
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(Folder, name + ".json")));
        capture = json.RootElement.Clone();
    }

    /// <summary>Folder holding the conformance pages and captures.</summary>
    public static string Folder { get; } = Path.Combine(FolderOf(), "Pages~");

    /// <summary>All pages as "group/name".</summary>
    public static IEnumerable<string> Names()
    {
        foreach (string file in Directory.GetFiles(Folder, "*.html", SearchOption.AllDirectories))
            yield return Path.ChangeExtension(Path.GetRelativePath(Folder, file), null).Replace('\\', '/');
    }

    /// <summary>Page name as "group/name".</summary>
    public string Name { get; }

    /// <summary>Captured viewport width.</summary>
    public int Width => capture.GetProperty("viewport")[0].GetInt32();

    /// <summary>Captured viewport height.</summary>
    public int Height => capture.GetProperty("viewport")[1].GetInt32();

    /// <summary>The rectangle the browser reports for each element with an id.</summary>
    public IEnumerable<(string Id, PageRect Bounds, float FontSize, string Color)> Elements()
    {
        foreach (var element in capture.GetProperty("elements").EnumerateObject())
            yield return (element.Name, RectOf(element.Value), element.Value.GetProperty("fontSize").GetSingle(), element.Value.GetProperty("color").GetString());
    }

    /// <summary>Where the text lines are, for the elements marked with data-lines.</summary>
    public IEnumerable<(string Id, List<PageRect> Lines)> Lines()
    {
        foreach (var element in capture.GetProperty("lines").EnumerateObject())
        {
            var lines = new List<PageRect>();
            foreach (var part in element.Value.EnumerateArray()) AddToLine(lines, RectOf(part));
            yield return (element.Name, lines);
        }
    }

    /// <summary>Browsers report one rectangle for each inline element on a line.</summary>
    private static void AddToLine(List<PageRect> lines, PageRect part)
    {
        if (lines.Count > 0 && lines[^1] is var line && part.X >= line.Right - 1f && part.CenterY > line.Y && part.CenterY < line.Bottom)
            lines[^1] = new PageRect(line.X, line.Y, part.Right - line.X, line.Height);
        else lines.Add(part);
    }

    private static PageRect RectOf(JsonElement json) => new(Number(json, "x"), Number(json, "y"), Number(json, "w"), Number(json, "h"));

    /// <summary>Reads one numeric field of a capture object.</summary>
    private static float Number(JsonElement json, string name) => json.GetProperty(name).GetSingle();

    private static string FolderOf([CallerFilePath] string path = "") => Path.GetDirectoryName(Path.GetFullPath(path));
}
