#nullable enable
namespace HtmlUi.Text;

/// <summary>Receives the straight edges of a flattened outline.</summary>
internal interface IEdgeSink
{
    /// <summary>Consumes one straight device-space edge; y points down.</summary>
    void Edge(float x0, float y0, float x1, float y1);
}
