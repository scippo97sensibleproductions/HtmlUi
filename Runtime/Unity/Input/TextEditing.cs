#nullable enable
using System;
using HtmlUi.Engine;

namespace HtmlUi.Unity;

/// <summary>Sends the keyboard to the text field that is being edited: characters, caret keys and the clipboard.</summary>
internal sealed class TextEditing(UiPage page, IHtmlUiKeyboard keyboard, IHtmlUiClipboard clipboard) : IDisposable
{
    /// <summary>Held-key repeat for caret keys.</summary>
    private readonly KeyRepeat repeat = new();
    private bool isEditing;

    /// <summary>
    /// Call once per frame. True when the keys held now belong to the field, so that they must not also move the focus
    /// or press buttons; Tab, Enter, Escape, Up and Down never do.
    /// </summary>
    public bool Poll(double time)
    {
        if (page.EditedField == null)
        {
            Dispose();
            return false;
        }
        // A keyboard/clipboard that throws must not abort the frame mid-edit or leak a started keyboard:
        // isEditing is set only after Start succeeds, and every later call is contained.
        try { keyboard.Start(); }
        // A keyboard may throw any exception type; contain it (control-flow exceptions excluded).
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { return false; }
        isEditing = true;
        KeyboardFrame frame;
        try { frame = keyboard.Read(); }
        // A keyboard may throw any exception type; contain it (control-flow exceptions excluded).
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { return false; }
        if (!string.IsNullOrEmpty(frame.Text)) page.TypeText(frame.Text);
        if (repeat.Poll(frame.Held, time) is { } key) page.PressEditKey(key, frame.Select, frame.Word);
        try { Run(frame.Command); }
        // A clipboard may throw any exception type; contain it so editing carries on (control-flow exceptions excluded).
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { }
        return frame.IsFieldKeyHeld;
    }

    /// <summary>Stops listening until the next Poll.</summary>
    public void Dispose()
    {
        if (!isEditing) return;
        isEditing = false;
        repeat.Reset();
        try { keyboard.Halt(); }
        // A keyboard may throw any exception type; contain it (control-flow exceptions excluded).
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { }
    }

    /// <summary>Clipboard shortcuts: select-all, paste, copy, cut (delete after cut).</summary>
    private void Run(EditCommand command)
    {
        if (command == EditCommand.SelectAll) page.PressEditKey(EditKey.SelectAll);
        if (command == EditCommand.Undo) page.PressEditKey(EditKey.Undo);
        if (command == EditCommand.Redo) page.PressEditKey(EditKey.Redo);
        if (command == EditCommand.Paste) page.TypeText(clipboard.Text);
        if (command is not (EditCommand.Copy or EditCommand.Cut) || page.SelectedText.Length == 0) return;
        clipboard.Text = page.SelectedText;
        if (command == EditCommand.Cut) page.PressEditKey(EditKey.Delete);
    }
}
