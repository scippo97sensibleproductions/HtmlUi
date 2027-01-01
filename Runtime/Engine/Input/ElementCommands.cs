#nullable enable
using HtmlUi.Dom;
using System.Linq;

namespace HtmlUi.Engine;

/// <summary>What pages can do on their own, without game code: open and close dialogs, and give the back key a button.</summary>
internal static class ElementCommands
{
    /// <summary>The standard button attributes: commandfor names a dialog, command is show-modal or close.</summary>
    public static void Run(Element button)
    {
        if (button.OwnerDocument.GetElementById(button.GetAttribute("commandfor") ?? "") is not { TagName: "dialog" } dialog) return;
        string command = button.GetAttribute("command")?.Trim() ?? "";
        if (command.Equals("show-modal", System.StringComparison.OrdinalIgnoreCase))
            dialog.SetAttribute("open", "");
        else if (command.Equals("request-close", System.StringComparison.OrdinalIgnoreCase))
        {
            if (dialog.HasAttribute("open") && dialog.DispatchEvent(new UiEvent("cancel"))) Close(dialog);
        }
        else if (command.Equals("close", System.StringComparison.OrdinalIgnoreCase))
            Close(dialog);
    }

    /// <summary>Clicking a summary toggles its details open; false when nothing toggled.</summary>
    public static bool ToggleDetails(Element summary)
    {
        if (summary.TagName != "summary" || summary.ParentElement is not { TagName: "details" } details) return false;
        if (details.HasAttribute("open")) details.RemoveAttribute("open");
        else details.SetAttribute("open", "");
        details.DispatchEvent(new UiEvent("toggle", bubbles: false));
        return true;
    }

    /// <summary>Closes an open dialog and fires its (non-bubbling) close event.</summary>
    public static void Close(Element dialog)
    {
        if (!dialog.HasAttribute("open")) return;
        dialog.RemoveAttribute("open");
        dialog.DispatchEvent(new UiEvent("close", bubbles: false));
    }

    /// <summary>What Enter in a text field clicks: the first button of its form that is not type="button". Null without a form.</summary>
    public static Element? SubmitButtonOf(Element field)
        => field.Closest(static e => e.TagName == "form") is { } form ? form.Subtree().FirstOrDefault(FormControls.IsSubmitButton) : null;

    /// <summary>The element that data-cancel on a dialog or the body names; the back key clicks it.</summary>
    public static Element? CancelButtonOf(Element scope)
        => scope.GetAttribute("data-cancel") is { } id ? scope.OwnerDocument.GetElementById(id.Trim().TrimStart('#')) : null;
}
