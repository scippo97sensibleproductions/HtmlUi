#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Text;

/// <summary>Shelf-packs rectangles onto fixed-size pages, opening shelves and pages on demand.</summary>
internal sealed class ShelfPacker
{
    private const int Border = 1;

    private readonly int pageSize;
    private readonly int maxPages;
    private readonly List<Shelf> shelves = [];
    private int pageCount;

    /// <summary>Creates a packer for square pages of <paramref name="pageSize"/> texels, at most <paramref name="maxPages"/>.</summary>
    public ShelfPacker(int pageSize, int maxPages)
    {
        this.pageSize = pageSize;
        this.maxPages = maxPages;
    }

    /// <summary>Number of pages opened so far; zero until the first successful pack.</summary>
    public int PageCount => pageCount;

    /// <summary>Drops all shelves and pages so packing restarts from an empty page.</summary>
    public void Reset()
    {
        shelves.Clear();
        pageCount = 0;
    }

    /// <summary>Tries to pack a width-by-height glyph; false when it fits no page within the limit.</summary>
    public bool TryPack(int width, int height, out PackedRect rect)
    {
        rect = default;
        int needW = width + Border * 2;
        int needH = height + Border * 2;
        if (needW > pageSize || needH > pageSize) return false;

        if (pageCount == 0) pageCount = 1;
        if (TryPackOnExisting(needW, needH, out int page, out int x, out int y))
        {
            rect = new PackedRect(page, x + Border, y + Border, width, height);
            return true;
        }
        if (pageCount < maxPages)
        {
            pageCount++;
            if (TryPackOnExisting(needW, needH, out page, out x, out y))
            {
                rect = new PackedRect(page, x + Border, y + Border, width, height);
                return true;
            }
        }
        return false;
    }

    /// <summary>Finds a shelf slot on an opened page, opening a shelf on the last page when one fits.</summary>
    private bool TryPackOnExisting(int needW, int needH, out int page, out int x, out int y)
    {
        page = -1; x = 0; y = 0;
        for (int i = 0; i < shelves.Count; i++)
        {
            Shelf s = shelves[i];
            if (s.Height < needH) continue;
            if (s.CursorX + needW <= pageSize)
            {
                page = s.PageIndex;
                x = s.CursorX;
                y = s.Y;
                s.CursorX += needW;
                return true;
            }
        }
        int last = pageCount - 1;
        if (last < 0) return false;
        int nextY = 0;
        for (int i = 0; i < shelves.Count; i++)
        {
            Shelf s = shelves[i];
            if (s.PageIndex == last && s.Y + s.Height > nextY) nextY = s.Y + s.Height;
        }
        if (nextY + needH > pageSize) return false;
        var shelf = new Shelf(last, nextY, needH) { CursorX = needW };
        shelves.Add(shelf);
        page = last;
        x = 0;
        y = nextY;
        return true;
    }

    /// <summary>One horizontal packing row on a page.</summary>
    private sealed class Shelf
    {
        public readonly int PageIndex;
        public readonly int Y;
        public readonly int Height;
        public int CursorX;

        /// <summary>Opens a shelf at a page/y with a fixed height and the cursor at the left edge.</summary>
        public Shelf(int pageIndex, int y, int height)
        {
            PageIndex = pageIndex; Y = y; Height = height; CursorX = 0;
        }
    }
}
