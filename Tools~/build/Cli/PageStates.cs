using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Cli;

/// <summary>
/// Puts a loaded page into a named state for preview: shows hidden elements, adds classes,
/// opens dialogs and checks controls, the way a player would reach those states.
/// </summary>
internal sealed class PageStates
{
    /// <summary>The class additions in order, as (target, class) pairs.</summary>
    private readonly List<(string Target, string Name)> classes = [];

    /// <summary>Ids whose hidden attribute is removed, in order.</summary>
    public List<string> Shows { get; } = [];

    /// <summary>Ids of dialogs to open, in order.</summary>
    public List<string> Opens { get; } = [];

    /// <summary>Ids of checkboxes or radio buttons to check, in order.</summary>
    public List<string> Checks { get; } = [];

    /// <summary>The class additions, as (target, class) pairs.</summary>
    public IReadOnlyList<(string Target, string Name)> Classes => classes;

    /// <summary>True when at least one state was asked for.</summary>
    public bool HasAny => Shows.Count > 0 || Opens.Count > 0 || Checks.Count > 0 || classes.Count > 0;

    /// <summary>Adds one "--class target:name" addition.</summary>
    public void AddClass(string target, string name) => classes.Add((target, name));

    /// <summary>
    /// Applies every asked-for state to the document. Returns false and sets
    /// <paramref name="error"/> when a name matches nothing, naming the flag and the value.
    /// </summary>
    public bool Apply(Document document, out string error)
    {
        foreach (string id in Shows)
        {
            if (document.GetElementById(id) is not { } shown)
            {
                error = $"--show {id}: no element with this id";
                return false;
            }
            shown.RemoveAttribute("hidden");
        }
        foreach (var (target, name) in classes)
        {
            var matched = new List<Element>();
            if (document.GetElementById(target) is { } byId) matched.Add(byId);
            else
                foreach (Element element in document.Elements)
                    if (string.Equals(element.TagName, target, StringComparison.OrdinalIgnoreCase)) matched.Add(element);
            if (matched.Count == 0)
            {
                error = $"--class {target}:{name}: no element with id '{target}' and no <{target}> element";
                return false;
            }
            foreach (Element element in matched) element.ClassList.Add(name);
        }
        foreach (string id in Opens)
        {
            if (document.GetElementById(id) is not { TagName: "dialog" } dialog)
            {
                error = $"--open {id}: no dialog with this id";
                return false;
            }
            // The same as a button with command="show-modal" in ElementCommands: the open
            // attribute is what makes the dialog visible and modal, and the next Update
            // brings focus and input in line with it.
            dialog.SetAttribute("open", "");
        }
        foreach (string id in Checks)
        {
            if (document.GetElementById(id) is not { } control)
            {
                error = $"--check {id}: no element with this id";
                return false;
            }
            if (!Check(control))
            {
                error = $"--check {id}: this element is not a checkbox or radio button";
                return false;
            }
        }
        error = "";
        return true;
    }

    /// <summary>
    /// Checks a checkbox or radio button the way a click does it in FormInput: the checked
    /// attribute, the radio group excluded through its name, then an input and a change
    /// event so page listeners see the same change a player makes. False for other elements.
    /// </summary>
    private static bool Check(Element control)
    {
        if (FormControls.IsCheckbox(control))
        {
            if (!control.HasAttribute("checked")) control.SetAttribute("checked", "");
        }
        else if (FormControls.IsRadio(control))
        {
            if (control.HasAttribute("checked")) return true;
            string name = control.GetAttribute("name");
            if (!string.IsNullOrEmpty(name))
                foreach (Element other in control.OwnerDocument.Elements)
                    if (FormControls.IsRadio(other) && other.GetAttribute("name") == name) other.RemoveAttribute("checked");
            control.SetAttribute("checked", "");
        }
        else return false;
        control.DispatchEvent(new UiEvent("input"));
        control.DispatchEvent(new UiEvent("change"));
        return true;
    }
}
