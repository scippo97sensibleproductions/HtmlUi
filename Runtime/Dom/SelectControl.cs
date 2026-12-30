#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace HtmlUi.Dom;

/// <summary>
/// Which option of a select is chosen. The selected attribute decides, then the value attribute of the select, then the
/// first option that is not disabled. Attributes and the :checked state follow every change, whoever makes it.
/// </summary>
public static class SelectControl
{
    /// <summary>The options of a select in the order of the page.</summary>
    public static IReadOnlyList<Element> OptionsOf(Element select)
    {
        ArgumentNullException.ThrowIfNull(select);
        return [.. Options(select)];
    }

    /// <summary>The option that the closed select shows, or null when there is none to show.</summary>
    public static Element? ChosenOf(Element select)
    {
        ArgumentNullException.ThrowIfNull(select);
        return MarkedIn(select) ?? Matching(select) ?? Options(select).FirstOrDefault(static o => !o.HasAttribute("disabled"));
    }

    /// <summary>The value of the chosen option, also before the player changed anything; null without a chosen option.</summary>
    public static string? ValueOf(Element select) => ChosenOf(select) is { } chosen ? ValueOfOption(chosen) : null;

    /// <summary>The value attribute of an option, or its text when it has none.</summary>
    public static string ValueOfOption(Element option)
    {
        ArgumentNullException.ThrowIfNull(option);
        return option.GetAttribute("value") ?? TextOf(option);
    }

    /// <summary>The text of an option on one line, without the spaces and line breaks around it.</summary>
    public static string TextOf(Element option)
    {
        ArgumentNullException.ThrowIfNull(option);
        return string.Join(' ', option.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>The select an option belongs to, or null.</summary>
    public static Element? SelectOf(Element option)
    {
        ArgumentNullException.ThrowIfNull(option);
        return FormControls.IsOption(option) ? option.ParentElement?.Closest(FormControls.IsSelect) : null;
    }

    /// <summary>Makes an option the chosen one and writes its value to the select. False when it was chosen already.</summary>
    internal static bool Choose(Element select, Element option)
    {
        bool isNew = ChosenOf(select) != option;
        Mark(select, option);
        select.SetAttribute("value", ValueOfOption(option));
        return isNew;
    }

    /// <summary>Called after the value, selected or disabled attribute of any element changed.</summary>
    internal static void AttributeChanged(Element element, string name)
    {
        if (FormControls.IsSelect(element))
        {
            if (name != "value" || !element.HasAttribute("value")) return;
            // A value that no option has yet waits for one, so a list can be filled after its value is set.
            Mark(element, Matching(element));
            Sync(element);
        }
        else if (SelectOf(element) is { } select)
        {
            if (name == "selected" && element.HasAttribute("selected")) Mark(select, element);
            if (MarkedIn(select) == element) Mirror(select, element);
            Sync(select);
        }
    }

    /// <summary>Called after options were added to or taken from a select or a group inside it.</summary>
    internal static void OptionsChanged(Node parent, Node? added)
    {
        if (parent is not Element { TagName: "select" or "optgroup" } element || element.Closest(FormControls.IsSelect) is not { } select) return;
        if (added is Element option && FormControls.IsOption(option) && option.HasAttribute("selected")) Mark(select, option);
        if (MarkedIn(select) is { } marked) Mirror(select, marked);
        // The option that the value named is gone. While options are being added, the right one may still come.
        else if (added == null && Matching(select) == null && ChosenOf(select) is { } fallback) Mirror(select, fallback);
        Sync(select);
    }

    /// <summary>Brings the :checked state of all options in line and has the select show the chosen one.</summary>
    internal static void Sync(Element select)
    {
        var chosen = ChosenOf(select);
        foreach (var option in Options(select)) option.SetStateBit(ElementState.Checked, option == chosen);
        select.MarkContentChanged();
        if (select.IsAttachedToDocument) select.OwnerDocument.Raise(DirtyKind.Style | DirtyKind.Layout);
    }

    /// <summary>The value attribute of the select, once there is one, always names the chosen option.</summary>
    private static void Mirror(Element select, Element option)
    {
        if (select.HasAttribute("value")) select.SetAttribute("value", ValueOfOption(option));
    }

    /// <summary>Only one option has the selected attribute; null takes it from all.</summary>
    private static void Mark(Element select, Element? option)
    {
        option?.SetAttribute("selected", "");
        foreach (var other in Options(select).ToList())
            if (other != option) other.RemoveAttribute("selected");
    }

    /// <summary>In a page that marks several, the last one counts, as in browsers.</summary>
    private static Element? MarkedIn(Element select) => Options(select).LastOrDefault(static o => o.HasAttribute("selected"));

    /// <summary>The option that the value attribute of the select names. Of several with that value, a marked one is meant.</summary>
    private static Element? Matching(Element select)
    {
        if (select.GetAttribute("value") is not { } value) return null;
        var named = Options(select).Where(o => ValueOfOption(o) == value).ToList();
        return named.LastOrDefault(static o => o.HasAttribute("selected")) ?? named.FirstOrDefault();
    }

    private static IEnumerable<Element> Options(Element select) => select.Subtree().Where(FormControls.IsOption);
}
