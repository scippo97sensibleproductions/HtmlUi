#nullable enable
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>
/// One gradient bitmap a painter asks for; sizes are device px, Scale converts CSS px inside the gradients. The mask
/// always covers the whole bitmap, and so does the gradient unless a tile says where it lies.
/// </summary>
public readonly record struct BakeRequest(
    GradientImage Image, GradientImage? Mask, float Width, float Height, float Scale, bool Repeat, GradientTile? Tile = null);
