#nullable enable
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>
/// What the box of an element was made from. As long as all of it is the same, the box is used again with everything
/// inside it. OwnDisplay is what the box is before its parent makes it block-level.
/// </summary>
internal sealed record BoxOrigin(LayoutConditions Conditions, int ContentVersion, int Depth, Display OwnDisplay)
{
    /// <summary>True when nothing the box was built from has changed, so the whole subtree can be reused.</summary>
    public bool IsStill(LayoutConditions conditions, int contentVersion, int depth)
        => ContentVersion == contentVersion && Depth == depth && Conditions == conditions;
}
