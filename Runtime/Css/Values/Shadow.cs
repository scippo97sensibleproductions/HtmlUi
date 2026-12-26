#nullable enable
namespace HtmlUi.Css;

/// <summary>A box or text shadow; blur is the CSS blur radius in px (its gaussian sigma is half of it).</summary>
public sealed record Shadow
{
    /// <summary>How far right the shadow sits, in px.</summary>
    public float OffsetX { get; init; }

    /// <summary>How far down the shadow sits, in px.</summary>
    public float OffsetY { get; init; }

    /// <summary>Blur radius in px; the gaussian sigma used for painting is half of this.</summary>
    public float Blur { get; init; }

    /// <summary>Growth of the shadow shape in px; positive grows, negative shrinks.</summary>
    public float Spread { get; init; }

    /// <summary>Shadow colour.</summary>
    public Color4 Color { get; init; }

    /// <summary>True for inset shadows (inside the box); always false for text shadows.</summary>
    public bool Inset { get; init; }
}
