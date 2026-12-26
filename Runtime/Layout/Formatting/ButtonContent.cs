#nullable enable
namespace HtmlUi.Layout;

/// <summary>Buttons and inputs differ from other boxes in one way: their content sits in the middle of a height that is larger.</summary>
internal static class ButtonContent
{
    /// <summary>Moves the laid out content of a button; everything else stays as it is.</summary>
    public static ContentResult Centre(LayoutBox box, in ContentResult content, float height)
    {
        float offset = (height - box.EdgesY - content.Height) / 2f;
        if (!box.IsControl || box.IsFlexContainer || !(offset > 0f)) return content;
        foreach (var child in box.ChildList)
        {
            child.StaticY += offset;
            child.FlowY += offset;
        }
        foreach (var fragment in box.FragmentList)
        {
            fragment.Top += offset;
            fragment.BaselineY += offset;
        }
        return content with { FirstBaseline = content.FirstBaseline + offset, LastBaseline = content.LastBaseline + offset };
    }
}
