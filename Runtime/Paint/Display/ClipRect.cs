#nullable enable
using HtmlUi.Css;

namespace HtmlUi.Paint;

/// <summary>One clip rectangle in local space plus the matrix that places it in device space.</summary>
internal readonly struct ClipRect
{
    /// <summary>Left edge in local space.</summary>
    public float X { get; }

    /// <summary>Top edge in local space.</summary>
    public float Y { get; }

    /// <summary>Width in local units.</summary>
    public float W { get; }

    /// <summary>Height in local units.</summary>
    public float H { get; }

    /// <summary>Corner radii of the clip in local units.</summary>
    public Corners<float> Radii { get; }

    /// <summary>Local-to-device (CSS px) matrix of the clipping box.</summary>
    public Affine2D Matrix { get; }

    /// <summary>Builds a clip from its local rect and placement.</summary>
    public ClipRect(float x, float y, float w, float h, Corners<float> radii, Affine2D matrix)
    {
        X = x; Y = y; W = w; H = h; Radii = radii; Matrix = matrix;
    }
}
