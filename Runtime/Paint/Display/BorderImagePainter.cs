#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>
/// Border image: nine slices of one picture drawn as textured quads. Neighbours share their edges exactly and only
/// edges without a neighbour fade out, so there is no seam at any scale or rotation. The geometry lives in
/// BorderImageFrame and SliceAxis, the tiles in SliceRun.
/// </summary>
internal static class BorderImagePainter
{
    /// <summary>Most tiles of the middle. A finer pattern gets larger tiles; it would cost megabytes of vertices.</summary>
    private const float MaxMiddleTiles = 2048f;

    /// <summary>Paints the picture. False without one, or while it is not available: the normal border is drawn then.</summary>
    public static bool TryPaint(QuadEmitter emit, in PaintStep step, PaintContext context)
    {
        var box = step.Box;
        var image = box.Style.BorderImage;
        if (image.Source is not { } source) return false;
        var area = BorderImageFrame.AreaOf(box, image.Outset);
        if (!TryGetPicture(source, area.Right - area.Left, area.Bottom - area.Top, box.Style.ImagePixelated, context, out var picture)) return false;
        var color = BoxGeometry.WithOpacity(Color4.White, step.Opacity);
        if (color.A > 0f) PaintSlices(emit, step, BorderImageFrame.Of(box, image, area, picture.Width, picture.Height), image, picture, color);
        return true;
    }

    /// <summary>The texture, its size and how much of that one texel is.</summary>
    private readonly record struct Picture(TextureRef Texture, float Width, float Height, float TexelX, float TexelY);

    /// <summary>A file has a size of its own; a gradient takes that of the area.</summary>
    private static bool TryGetPicture(CssImage source, float areaWidth, float areaHeight, bool isPixelated, PaintContext context, out Picture picture)
    {
        picture = default;
        if (source is GradientImage gradient)
        {
            var baker = new BackgroundBaker(context);
            if (!baker.TryPicture(gradient, areaWidth, areaHeight, out int id)) return false;
            float texel = MathF.Max(1f / baker.Scale, MathF.Max(areaWidth, areaHeight) / BackgroundBaker.MaxTileDevice);
            picture = new Picture(TextureRef.Baked(id, repeat: false), areaWidth, areaHeight, texel, texel);
            return true;
        }
        if (source is not UrlImage { Address.Length: > 0 } url || context.Images is null || !context.Images.TryGetSize(url.Address, out float width, out float height)
            || !(width > 0f) || !(height > 0f) || !float.IsFinite(width) || !float.IsFinite(height)) return false;
        picture = new Picture(TextureRef.Image(url.Address, isPixelated, repeat: false), width, height, 1f, 1f);
        return true;
    }

    /// <summary>Draws the middle (with fill), the sides and the corners.</summary>
    private static void PaintSlices(QuadEmitter emit, in PaintStep step, in BorderImageFrame frame, BorderImage image, in Picture picture, Color4 color)
    {
        SliceAxis x = frame.Columns(picture.TexelX), y = frame.Rows(picture.TexelY);
        var (widths, slices) = (frame.Widths, frame.Slices);
        // The slice of a side keeps its proportions, so its thickness decides how long one tile is.
        var top = x.Between(image.RepeatX, x.Middle * BorderImageFrame.Factor(widths.Top, slices.Top));
        var bottom = x.Between(image.RepeatX, x.Middle * BorderImageFrame.Factor(widths.Bottom, slices.Bottom));
        var left = y.Between(image.RepeatY, y.Middle * BorderImageFrame.Factor(widths.Left, slices.Left));
        var right = y.Between(image.RepeatY, y.Middle * BorderImageFrame.Factor(widths.Right, slices.Right));

        var (middleX, middleY) = image.IsFilled ? MiddleRuns(frame, image, x, y) : default;
        bool hasMiddle = middleX.Count > 0 && middleY.Count > 0;
        if (hasMiddle) PaintSlice(emit, step, middleX, middleY, picture, color);
        PaintSlice(emit, step, top, y.Leading(hasMiddle), picture, color);
        PaintSlice(emit, step, bottom, y.Trailing(hasMiddle), picture, color);
        PaintSlice(emit, step, x.Leading(hasMiddle), left, picture, color);
        PaintSlice(emit, step, x.Trailing(hasMiddle), right, picture, color);
        PaintSlice(emit, step, x.Leading(x.IsJoined(top)), y.Leading(y.IsJoined(left)), picture, color);
        PaintSlice(emit, step, x.Trailing(x.IsJoined(top)), y.Leading(y.IsJoined(right)), picture, color);
        PaintSlice(emit, step, x.Leading(x.IsJoined(bottom)), y.Trailing(y.IsJoined(left)), picture, color);
        PaintSlice(emit, step, x.Trailing(x.IsJoined(bottom)), y.Trailing(y.IsJoined(right)), picture, color);
    }

    /// <summary>Tiles of the middle on both axes, made larger when there would be too many.</summary>
    private static (SliceRun X, SliceRun Y) MiddleRuns(in BorderImageFrame frame, BorderImage image, in SliceAxis x, in SliceAxis y)
    {
        bool isStretchedX = image.RepeatX == BorderImageRepeat.Stretch, isStretchedY = image.RepeatY == BorderImageRepeat.Stretch;
        var (factorX, factorY) = frame.MiddleFactors;
        float tileX = x.Middle * factorX, tileY = y.Middle * factorY;
        float excess = (isStretchedX ? 1f : (x.InnerTo - x.InnerFrom) / tileX) * (isStretchedY ? 1f : (y.InnerTo - y.InnerFrom) / tileY) / MaxMiddleTiles;
        if (excess > 1f && float.IsFinite(excess))
        {
            float grow = isStretchedX || isStretchedY ? excess : MathF.Sqrt(excess);
            (tileX, tileY) = (tileX * grow, tileY * grow);
        }
        return (x.Between(image.RepeatX, tileX), y.Between(image.RepeatY, tileY));
    }

    /// <summary>Draws every tile of one slice.</summary>
    private static void PaintSlice(QuadEmitter emit, in PaintStep step, in SliceRun across, in SliceRun down, in Picture picture, Color4 color)
    {
        for (int row = 0; row < down.PieceCount; row++)
        {
            if (!down.TryGetPiece(row, out var y)) continue;
            for (int column = 0; column < across.PieceCount; column++)
            {
                if (!across.TryGetPiece(column, out var x)) continue;
                emit.Emit(new QuadShape
                {
                    X = x.From, Y = y.From, W = x.To - x.From, H = y.To - y.From,
                    BoxCx = (x.EdgeFrom + x.EdgeTo) * 0.5f, BoxHx = (x.EdgeTo - x.EdgeFrom) * 0.5f,
                    BoxCy = (y.EdgeFrom + y.EdgeTo) * 0.5f, BoxHy = (y.EdgeTo - y.EdgeFrom) * 0.5f,
                    Mode = PaintMode.Texture, Color = color, Texture = picture.Texture,
                    U0 = x.U0 / picture.Width, U1 = x.U1 / picture.Width, V0 = y.U0 / picture.Height, V1 = y.U1 / picture.Height,
                }, step);
            }
        }
    }
}
