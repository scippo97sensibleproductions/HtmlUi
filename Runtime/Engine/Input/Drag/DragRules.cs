#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>Which elements can be dragged and which can be dropped on.</summary>
internal static class DragRules
{
    /// <summary>True for a draggable="true" that is in the page and neither disabled nor inside something disabled.</summary>
    public static bool CanDrag(Element element) => IsDraggable(element) && element.IsAttachedToDocument && IsEnabled(element);

    /// <summary>The draggable that a press on an element picks up, or null.</summary>
    public static Element? DraggableAt(Element? element)
        => element?.Closest(IsDraggable) is { } draggable && draggable.IsAttachedToDocument && IsEnabled(element) ? draggable : null;

    /// <summary>What gets the drag events for something under the pointer; nothing disabled does.</summary>
    public static Element? TargetAt(Element? element) => element != null && element.IsAttachedToDocument && IsEnabled(element) ? element : null;

    /// <summary>False for a disabled element and for everything inside one.</summary>
    public static bool IsEnabled(Element element) => element.Closest(static e => e.HasAttribute("disabled")) == null;

    /// <summary>
    /// Where keyboard and gamepad stop during a drag: focusable elements that a dragover listener looks after. Of several
    /// inside each other it is the outermost, so a slot counts and the item in it does not. A tabindex of -1 counts too.
    /// </summary>
    public static bool IsStop(Element element)
    {
        if (!FocusRules.CanFocus(element) || !IsEnabled(element)) return false;
        for (var at = element; at != null; at = at.ParentElement)
        {
            if (at != element && FocusRules.CanFocus(at)) return false;
            if (at.HasListener("dragover")) return true;
        }
        return false;
    }

    private static bool IsDraggable(Element element) => string.Equals(element.GetAttribute("draggable")?.Trim(), "true", System.StringComparison.OrdinalIgnoreCase);
}
