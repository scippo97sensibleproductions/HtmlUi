#nullable enable
namespace HtmlUi.Layout;

/// <summary>
/// Outcome of laying out a box's content. Baselines are measured from the box's border-box top. The margins are what
/// collapsed out through the content edges; only block formatting returns any.
/// </summary>
internal readonly record struct ContentResult(
    float Height,
    float? FirstBaseline = null,
    float? LastBaseline = null,
    MarginStrut TopMargin = default,
    MarginStrut BottomMargin = default,
    bool CollapsesThrough = false);
