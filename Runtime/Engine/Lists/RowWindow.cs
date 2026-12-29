#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Layout;

namespace HtmlUi.Engine;

/// <summary>
/// Decides which rows of a virtual list are near the visible part, and makes the empty elements that take the place of
/// the others. All rows are equally high.
/// </summary>
internal sealed class RowWindow(Element container, float rowHeight, Func<float> viewportHeight)
{
    /// <summary>Rows built above and below the visible ones, so that a short scroll builds nothing.</summary>
    private const int Spare = 4;

    /// <summary>A list that is higher than this many screens does not scroll by itself.</summary>
    private const float MaxScreens = 4f;

    /// <summary>Distances that differ by less than this are the same; layout rounds.</summary>
    private const float Tolerance = 0.5f;

    /// <summary>How exact a place far down in a long list is.</summary>
    private const float Precision = 1e-6f;

    /// <summary>Layout cuts everything that is larger.</summary>
    private const double MaxHeight = 1e7;

    private readonly List<Element> spacers = [];
    private float gap;
    private bool isHeightReported;
    private bool isGrowthReported;
    private bool isSizeReported;

    /// <summary>The first row of the window.</summary>
    public int First { get; private set; }

    /// <summary>The row after the last one of the window.</summary>
    public int End { get; private set; }

    /// <summary>Moves the window when a visible row is missing from it; false when it can stay and the empty elements are right.</summary>
    public bool Follow(int count)
    {
        var (first, end) = Visible(count);
        float newGap = GapOf(container);
        bool isEnough = first >= First && end <= End && End <= count;
        if (isEnough && newGap == gap) return false;
        gap = newGap;
        if (!isEnough) (First, End) = (Math.Max(first - Spare, 0), Math.Min(end + Spare, count));
        return true;
    }

    /// <summary>The rows that are at least partly visible. Before the first layout none are known to be.</summary>
    private (int First, int End) Visible(int count)
    {
        if (count == 0 || container.GetBox() is not { } box) return (0, 0);
        float view = Math.Min(ViewOf(box), viewportHeight() * MaxScreens), top = box.ScrollY - box.Padding.Top;
        int first = (int)Math.Clamp(Math.Floor(top / rowHeight), 0, count - 1);
        int end = (int)Math.Clamp(Math.Ceiling((top + view) / rowHeight), first + 1, count);
        return (first, end);
    }

    /// <summary>The rows with empty elements between them, where rows are missing. The indices must rise.</summary>
    public List<Element> Arrange(IEnumerable<int> shown, int count, Func<int, Element> rowAt)
    {
        var children = new List<Element>();
        int next = 0, used = 0;
        foreach (int index in shown)
        {
            AddSpacers(children, index - next, ref used);
            children.Add(rowAt(index));
            next = index + 1;
        }
        AddSpacers(children, count - next, ref used);
        return children;
    }

    /// <summary>An even number of missing rows gets two elements, so that :nth-child(odd) still finds the same rows.</summary>
    private void AddSpacers(List<Element> children, int missing, ref int used)
    {
        if (missing <= 0) return;
        int parts = missing % 2 == 1 ? 1 : 2;
        // The layout adds one gap after each part; the missing rows would have had one each.
        float height = Math.Max(missing * rowHeight - parts * gap, 0f);
        for (int i = 0; i < parts; i++)
        {
            if (used == spacers.Count) spacers.Add(container.OwnerDocument.CreateElement("div"));
            var spacer = spacers[used++];
            spacer.SetAttribute("style", StyleOf(i == 0 ? height : 0f));
            children.Add(spacer);
        }
    }

    /// <summary>Says everything that a rule such as "#list > *" could change.</summary>
    private static string StyleOf(float height) => string.Create(CultureInfo.InvariantCulture,
        $"display: block; position: static; visibility: hidden; flex: none; order: 0; box-sizing: border-box; width: auto; height: {height:0.###}px; min-height: 0; max-height: none; margin: 0; padding: 0; border: 0; transform: none; transition: none; animation: none");

    /// <summary>Reports rows that are not as high as promised, and a list that grows instead of scrolling. Needs new boxes.</summary>
    public void Check(List<(int Index, Element Row)> rows, int count)
    {
        if (ElementStyles.Find(container) is not { IsRendered: true } || container.GetBox() is not { } box) return;
        if (!isSizeReported && (double)count * rowHeight > MaxHeight)
        {
            isSizeReported = true;
            Report("LIST004", string.Create(CultureInfo.InvariantCulture, $"the virtual list {Name(container)} is higher than {MaxHeight:0}px, so its last rows cannot be reached"), "show fewer items, for example in pages");
        }
        if (!isGrowthReported && count > 0 && HidesRowsForever(box))
        {
            isGrowthReported = true;
            Report("LIST003", $"the virtual list {Name(container)} does not scroll by itself, so most of its rows are never built", "give it a height and overflow-y: auto");
        }
        if (isHeightReported) return;
        (int Index, float Y)? before = null;
        foreach (var (index, row) in rows)
        {
            if (row.GetBox() is not { } rowBox || rowBox.Parent != box)
            {
                ReportHeight("are not blocks below each other", "use display: block or flex for the row, and do not hide single rows");
                return;
            }
            if (before is { } other && Math.Abs(rowBox.Y - other.Y - (index - other.Index) * rowHeight) > Math.Max(Tolerance, Math.Abs(rowBox.Y) * Precision))
            {
                float real = (rowBox.Y - other.Y) / (index - other.Index);
                ReportHeight(string.Create(CultureInfo.InvariantCulture, $"are {real:0.##}px apart, not {rowHeight:0.##}px"),
                    "all rows need the same height; rowHeight is that height with its margin or gap, and margins above and below at once do not work");
                return;
            }
            before = (index, rowBox.Y);
        }
    }

    /// <summary>True for a list whose rows stick out of it, and for one that grows with its rows until far below the screen.</summary>
    private bool HidesRowsForever(LayoutBox box)
        => box.Style.OverflowY == Overflow.Visible && box.ScrollHeight > ViewOf(box) + Tolerance || viewportHeight() is > 0f and var screen && ViewOf(box) > screen * MaxScreens;

    private void ReportHeight(string problem, string hint)
    {
        isHeightReported = true;
        Report("LIST002", $"the rows of the virtual list {Name(container)} {problem}", hint);
    }

    private void Report(string code, string message, string hint)
        => container.OwnerDocument.Diagnostics.Warn(code, message, hint, "", container.SourceLine, container.SourceColumn);

    /// <summary>What messages call a list.</summary>
    public static string Name(Element container) => container.Id.Length > 0 ? "#" + container.Id : $"<{container.TagName}>";

    /// <summary>The height that is visible at once.</summary>
    public static float ViewOf(LayoutBox box) => Math.Max(box.Height - box.Border.Top - box.Border.Bottom, 0f);

    /// <summary>Only a flex column puts space between its children.</summary>
    private static float GapOf(Element container)
        => ElementStyles.Find(container)?.Main is { Display: Display.Flex or Display.InlineFlex, FlexDirection: FlexDirection.Column } style
            ? Math.Max(style.RowGap.Resolve(0f, 0f), 0f) : 0f;
}
