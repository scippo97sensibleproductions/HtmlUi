#nullable enable
using HtmlUi.Text;

namespace HtmlUi.Layout;

/// <summary>What the layout of every box depends on besides the document tree. Boxes of another engine are never used again.</summary>
internal sealed record LayoutConditions(LayoutEngine Engine, FontLibrary? Fonts, IImageMetrics? Images, float ViewportWidth, float ViewportHeight, int DocumentVersion);
