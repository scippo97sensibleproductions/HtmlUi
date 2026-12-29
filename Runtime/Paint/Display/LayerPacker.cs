#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Paint;

/// <summary>
/// Finds room for fading groups in layers, which are textures as large as the page. A group keeps its place on the
/// page when that is free, so groups beside each other share one layer; others move to a free place.
/// </summary>
internal sealed class LayerPacker
{
    /// <summary>A layer takes as much memory as the page (8 MB at 1920x1080), so there are few.</summary>
    public const int MaxLayers = 4;

    /// <summary>With more groups than this in a layer, searching for a free place takes longer than it is worth.</summary>
    private const int MaxSearched = 64;

    private readonly List<DeviceRect>[] taken = [[], [], [], []];
    private DeviceRect page;

    /// <summary>Forgets all groups; the size of the page is 0 when it is not known.</summary>
    public void Begin(float width, float height)
    {
        page = width > 0f && height > 0f ? new DeviceRect(0f, 0f, width, height) : new DeviceRect(-32768f, -32768f, 32768f, 32768f);
        foreach (var layer in taken) layer.Clear();
    }

    /// <summary>The part that can be seen on the page.</summary>
    public DeviceRect Visible(in DeviceRect bounds) => bounds.Intersect(page);

    /// <summary>Reserves room for a group in whole px.</summary>
    /// <param name="bounds">Everything the group draws, also outside the page.</param>
    /// <param name="above">The group shows layers up to this one, so it has to be in a later one.</param>
    /// <param name="layer">The layer, from 1.</param>
    /// <param name="moveX">How far right of its place on the page the group is drawn.</param>
    /// <param name="moveY">How far below its place on the page the group is drawn.</param>
    public bool TryPlace(in DeviceRect bounds, int above, out int layer, out float moveX, out float moveY)
    {
        (moveX, moveY) = (0f, 0f);
        var visible = Visible(bounds);
        for (layer = above + 1; layer <= MaxLayers; layer++)
        {
            var others = taken[layer - 1];
            if (IsFree(others, visible) || TryMove(others, bounds, out moveX, out moveY))
            {
                others.Add(visible.Moved(moveX, moveY));
                return true;
            }
        }
        return false;
    }

    /// <summary>Tries the places right of and below every other group. What hangs over the edge of the page stays, because moving would show it.</summary>
    private bool TryMove(List<DeviceRect> others, in DeviceRect bounds, out float moveX, out float moveY)
    {
        (moveX, moveY) = (0f, 0f);
        if (others.Count > MaxSearched || !page.Contains(bounds)) return false;
        foreach (var other in others)
        {
            if (IsFreeAt(others, bounds, other.Right, other.Top, out moveX, out moveY)
                || IsFreeAt(others, bounds, other.Left, other.Bottom, out moveX, out moveY)
                || IsFreeAt(others, bounds, 0f, other.Bottom, out moveX, out moveY)) return true;
        }
        (moveX, moveY) = (0f, 0f);
        return false;
    }

    private bool IsFreeAt(List<DeviceRect> others, in DeviceRect bounds, float left, float top, out float moveX, out float moveY)
    {
        (moveX, moveY) = (left - bounds.Left, top - bounds.Top);
        var moved = bounds.Moved(moveX, moveY);
        return page.Contains(moved) && IsFree(others, moved);
    }

    private static bool IsFree(List<DeviceRect> others, in DeviceRect rect)
    {
        foreach (var other in others)
            if (other.Overlaps(rect)) return false;
        return true;
    }
}
