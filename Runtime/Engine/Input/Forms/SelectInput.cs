#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Layout;

namespace HtmlUi.Engine;

/// <summary>
/// Opens the list of a select, moves through its options and chooses one. While the list is open, the focus is on an
/// option; closing gives it back to the select.
/// </summary>
internal sealed class SelectInput(FocusController focus, Action<Element, bool> focusInView)
{
    private readonly Popup popup = new(focus);

    /// <summary>The option that submit chooses. It gets the focus as soon as the list is laid out.</summary>
    private Element? active;
    private bool isFocusVisible;
    private bool isPressOnList;

    /// <summary>True while a list is open.</summary>
    public bool IsOpen => popup.Owner != null;

    /// <summary>True for the select whose list is open.</summary>
    public bool IsOpenListOf(Element element) => popup.Owner == element;

    /// <summary>A click on a select opens or closes its list, one on an option chooses it. False for other controls.</summary>
    public bool Click(Element control)
    {
        if (FormControls.IsSelect(control))
        {
            if (popup.Owner != control) Open(control);
            else if (!isPressOnList) popup.Close();
            isPressOnList = false;
            return true;
        }
        if (!FormControls.IsOption(control)) return false;
        if (SelectControl.SelectOf(control) is { } select && popup.Owner == select) Choose(select, control);
        return true;
    }

    /// <summary>Closes without a choice; false when no list is open.</summary>
    public bool Close() => popup.Close();

    /// <summary>A press outside closes the list. One on its empty parts, which belong to the select, does nothing.</summary>
    public void Press(Element? target, LayoutBox? box)
    {
        isPressOnList = IsOpen && target == popup.Owner && box is { Kind: BoxKind.Picker };
        popup.Press(target);
    }

    /// <summary>The focus left the list, which closes it.</summary>
    public void FocusChanged(Element? focused) => popup.FocusChanged(focused);

    /// <summary>Under the mouse an option gets the focus, but nothing scrolls.</summary>
    public void Hover(Element hovered)
    {
        if (hovered.Closest(FormControls.IsOption) is not { } option || !popup.Contains(option) || !CanChoose(option)) return;
        (active, isFocusVisible) = (option, false);
        focus.Focus(option, visible: false);
    }

    /// <summary>Up and down move to the next option that is not disabled; the list keeps all other directions to itself.</summary>
    public bool Navigate(NavDirection direction)
    {
        if (popup.Owner is not { } select || direction is NavDirection.Left or NavDirection.Right) return false;
        var options = SelectControl.OptionsOf(select);
        int step = direction == NavDirection.Down ? 1 : -1;
        int at = IndexOf(options, active);
        int next = at < 0 ? (step > 0 ? 0 : options.Count - 1) : at + step;
        while (next >= 0 && next < options.Count && !CanChoose(options[next])) next += step;
        if (next < 0 || next >= options.Count) return false;
        (active, isFocusVisible) = (options[next], true);
        FocusActive();
        return true;
    }

    /// <summary>Brings the open list in line with a page that was laid out again: options may have come, gone or changed.</summary>
    public void Refresh()
    {
        popup.Refresh();
        if (popup.Owner is not { } select) return;
        if (active == null || SelectControl.SelectOf(active) != select || !CanChoose(active)) active = FirstChoice(select);
        if (active != null) FocusActive();
        else if (focus.Focused != select) focus.Focus(select, isFocusVisible);
    }

    private void Open(Element select)
    {
        popup.Open(select);
        active = FirstChoice(select);
        isFocusVisible = (select.State & ElementState.FocusVisible) != 0;
    }

    /// <summary>All state is changed before the events: attributes, then focus, then input and change on the select.</summary>
    private void Choose(Element select, Element option)
    {
        bool isNew = SelectControl.Choose(select, option);
        popup.Close();
        if (!isNew) return;
        select.DispatchEvent(new UiEvent("input"));
        select.DispatchEvent(new UiEvent("change"));
    }

    /// <summary>Fails without harm before the first layout of the list; Refresh then tries again.</summary>
    private void FocusActive()
    {
        if (active == null || active == focus.Focused) return;
        focusInView(active, isFocusVisible);
    }

    /// <summary>The chosen option, or the first other one that can be chosen.</summary>
    private static Element? FirstChoice(Element select)
        => SelectControl.ChosenOf(select) is { } chosen && CanChoose(chosen) ? chosen : SelectControl.OptionsOf(select).FirstOrDefault(CanChoose);

    /// <summary>An option without a style yet belongs to a list that is about to be shown.</summary>
    private static bool CanChoose(Element option)
        => !option.HasAttribute("disabled") && !option.HasAttribute("hidden")
            && ElementStyles.Find(option)?.Main is not { Display: Display.None } and not { Visibility: Visibility.Hidden };

    private static int IndexOf(IReadOnlyList<Element> options, Element? option)
    {
        for (int i = 0; i < options.Count; i++)
            if (options[i] == option) return i;
        return -1;
    }
}
