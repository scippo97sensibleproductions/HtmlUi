using System.Collections.Generic;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;

namespace HtmlUi.Tests.Engine.Lists;

/// <summary>An item as a game would have it.</summary>
internal sealed record Player(int Id, string Name, bool IsLocked = false);

/// <summary>A page of 400 x 300 px with a list of 200 px and rows of 20 px, between two buttons.</summary>
internal sealed class ListPage
{
    public const int RowHeight = 20;

    private const string Css = "body { margin: 0; font-size: 10px } button, input { display: block; box-sizing: border-box; border: 0; padding: 0; margin: 0; height: 20px; width: 100px }"
        + " #list { height: 200px; width: 300px; overflow-y: auto } .row { height: 20px; display: flex } .row:nth-child(odd) { opacity: .5 }";

    public const string ButtonRow = "<div class=row><button class=buy><span class=name></span></button></div>";
    public const string FieldRow = "<div class=row><input class=field></div>";

    private double time;

    public ListPage(string row = ButtonRow, string css = "")
    {
        string html = $"<!doctype html><html><head><title>t</title><meta name=viewport content='width=400,height=300'><style>{Css}{css}</style></head>"
            + $"<body><button id=before>b</button><div id=list>old <i>content</i></div><button id=after>a</button><template id=row>{row}</template></body></html>";
        Page = UiPage.Load("t.html", new MemoryLoader().Add("t.html", html), new NoImages());
        Page.SetViewport(400, 300);
        Page.Prepare(0);
    }

    public UiPage Page { get; }
    public Element Container => Page.Get("list");
    public LayoutBox Box => Container.GetBox();
    public List<int> Filled { get; } = [];

    /// <summary>Rows without the empty elements between them.</summary>
    public List<Element> Rows => [.. Container.ChildElements.Where(static e => e.ClassList.Contains("row"))];

    public string Names => string.Join(" ", Rows.Select(static r => r.TextContent));

    public PageList<Player, int> Add() => Page.AddList("row", Container, (Player p) => p.Id, Fill);

    public PageList<Player, int> AddVirtual(float rowHeight = RowHeight) => Page.AddVirtualList("row", Container, rowHeight, (Player p) => p.Id, Fill);

    public bool Update() => Page.Update(time += 0.01);

    /// <summary>Players with these ids, named after them.</summary>
    public static List<Player> Players(params int[] ids) => [.. ids.Select(static id => new Player(id, "p" + id))];

    public static List<Player> Many(int count) => Players([.. Enumerable.Range(0, count)]);

    /// <summary>The item that has the focus, or -1.</summary>
    public static int FocusedId(PageList<Player, int> list, UiPage page) => list.TryGetItem(page.FocusedElement, out var player) ? player.Id : -1;

    /// <summary>The row of every visible place is there, is the right one and is where a complete list would have it.</summary>
    public string MissingRows(PageList<Player, int> list, IReadOnlyList<Player> items)
    {
        var problems = new List<string>();
        int first = (int)(Box.ScrollY / RowHeight), end = System.Math.Min((int)System.Math.Ceiling((Box.ScrollY + Box.Height) / RowHeight), items.Count);
        for (int i = first; i < end; i++)
        {
            if (list.RowOf(items[i].Id) is not { } row) problems.Add($"{i} missing");
            else if (System.Math.Abs(row.GetBox().Y - i * RowHeight) > 0.1f) problems.Add($"{i} at {row.GetBox().Y}");
            else if (row.GetBox().Style.Opacity != (i % 2 == 0 ? 0.5f : 1f)) problems.Add($"{i} has the wrong stripe");
        }
        if (Box.ScrollHeight != System.Math.Max(items.Count * RowHeight, Box.Height)) problems.Add("height " + Box.ScrollHeight);
        return string.Join(", ", problems);
    }

    private void Fill(Element row, Player player)
    {
        Filled.Add(player.Id);
        if (row.QuerySelector(".name") is { } name) name.TextContent = player.Name;
        row.QuerySelector(".field")?.SetAttribute("value", player.Name);
        row.QuerySelector(".buy")?.ToggleAttribute("disabled", player.IsLocked);
    }
}
