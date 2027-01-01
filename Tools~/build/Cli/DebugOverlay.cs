#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Engine;
using HtmlUi.Layout;
using HtmlUi.Raster;

namespace HtmlUi.Cli;

/// <summary>Draws layout structure over a render: border boxes, padding boxes and the focused control.</summary>
internal static class DebugOverlay
{
    /// <summary>Paints the chosen overlay ("box", "focus" or "all") onto a finished render.</summary>
    public static void Draw(RasterImage image, UiPage page, string overlay)
    {
        if (page.RootBox is not { } root) return;
        if (overlay is "box" or "all")
        {
            var pending = new Stack<LayoutBox>();
            pending.Push(root);
            while (pending.TryPop(out LayoutBox? popped) && popped is { } box)
            {
                foreach (LayoutBox child in box.Children) pending.Push(child);
                Stroke(image, box.X, box.Y, box.Width, box.Height, 0, 255, 255, 255);
                float px = box.X + box.Border.Left + box.Padding.Left;
                float py = box.Y + box.Border.Top + box.Padding.Top;
                float pw = box.Width - box.Border.Left - box.Border.Right - box.Padding.Left - box.Padding.Right;
                float ph = box.Height - box.Border.Top - box.Border.Bottom - box.Padding.Top - box.Padding.Bottom;
                Stroke(image, px, py, pw, ph, 255, 0, 255, 255);
            }
        }
        if (overlay is "focus" or "all" && page.FocusedElement?.GetBox() is { } focused)
        {
            for (int i = 0; i < 2; i++) Stroke(image, focused.X - i, focused.Y - i, focused.Width + 2 * i, focused.Height + 2 * i, 255, 255, 0, 255);
        }
    }

    private static void Stroke(RasterImage image, float x, float y, float width, float height, byte r, byte g, byte b, byte a)
    {
        int x0 = Math.Max(0, (int)MathF.Floor(x)), x1 = Math.Min(image.Width - 1, (int)MathF.Ceiling(x + width) - 1);
        int y0 = Math.Max(0, (int)MathF.Floor(y)), y1 = Math.Min(image.Height - 1, (int)MathF.Ceiling(y + height) - 1);
        if (x0 > x1 || y0 > y1) return;
        for (int px = x0; px <= x1; px++) { image.SetPixel(px, y0, r, g, b, a); image.SetPixel(px, y1, r, g, b, a); }
        for (int py = y0; py <= y1; py++) { image.SetPixel(x0, py, r, g, b, a); image.SetPixel(x1, py, r, g, b, a); }
    }
}
