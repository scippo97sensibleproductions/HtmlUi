#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>
/// Something that is open on top of the page and belongs to one element, its owner. It closes when the player presses or
/// focuses something outside, and when the owner cannot be used any more. Only one is open at a time. PopupPlacement in
/// Paint decides where it is.
/// </summary>
internal sealed class Popup(FocusController focus)
{
    /// <summary>The element whose popup is open, or null. Everything inside the owner counts as part of the popup.</summary>
    public Element? Owner { get; private set; }

    /// <summary>Opens the popup of an element, which :open then matches; one that was open closes.</summary>
    public void Open(Element owner)
    {
        Close();
        Owner = owner;
        owner.State |= ElementState.Open;
    }

    /// <summary>Closes and gives the focus back to the owner when it is inside. False when nothing was open.</summary>
    public bool Close()
    {
        if (Owner is not { } owner) return false;
        Owner = null;
        owner.State &= ~ElementState.Open;
        if (focus.Focused is { } inside && inside != owner && IsPartOf(owner, inside))
            focus.Focus(owner, (inside.State & ElementState.FocusVisible) != 0);
        return true;
    }

    /// <summary>True for the owner and everything in it.</summary>
    public bool Contains(Element? element) => Owner is { } owner && IsPartOf(owner, element);

    /// <summary>A press outside closes, and then does what it would do anyway.</summary>
    public void Press(Element? target)
    {
        if (!Contains(target)) Close();
    }

    /// <summary>The focus went somewhere else, or nowhere.</summary>
    public void FocusChanged(Element? focused)
    {
        if (!Contains(focused)) Close();
    }

    /// <summary>Closes when the owner is gone, hidden, disabled or covered by a dialog.</summary>
    public void Refresh()
    {
        if (Owner is { } owner && (!FocusRules.CanFocus(owner) || !ModalScope.Allows(ModalScope.Find(owner.OwnerDocument), owner))) Close();
    }

    private static bool IsPartOf(Element owner, Element? element) => element?.Closest(e => e == owner) != null;
}
