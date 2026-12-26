#nullable enable
using UnityEngine;

namespace HtmlUi.Unity;

/// <summary>One batch texture with its shader parameters.</summary>
internal readonly record struct ResolvedTexture(Texture Texture, bool FlipV, bool Repeat, bool Pixelated, bool IsSrgb)
{
    /// <summary>No texture: what needs one is invisible.</summary>
    public static ResolvedTexture Missing => default;
}
