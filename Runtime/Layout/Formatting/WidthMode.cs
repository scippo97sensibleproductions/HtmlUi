#nullable enable
namespace HtmlUi.Layout;

/// <summary>How an auto width is resolved.</summary>
internal enum WidthMode
{
    /// <summary>Fills the containing width minus margins: a block in normal flow.</summary>
    Fill,
    /// <summary>min(max-content, max(min-content, available)): inline-block, absolute, flex items.</summary>
    ShrinkToFit,
}
