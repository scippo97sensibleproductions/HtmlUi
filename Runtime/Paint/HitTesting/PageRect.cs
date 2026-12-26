#nullable enable
namespace HtmlUi.Paint;

/// <summary>An upright rectangle in page px.</summary>
public readonly record struct PageRect(float X, float Y, float Width, float Height)
{
    /// <summary>Right edge.</summary>
    public float Right => X + Width;

    /// <summary>Bottom edge.</summary>
    public float Bottom => Y + Height;

    /// <summary>Horizontal centre.</summary>
    public float CenterX => X + Width / 2f;

    /// <summary>Vertical centre.</summary>
    public float CenterY => Y + Height / 2f;
}
