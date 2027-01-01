#nullable enable
using System;
using System.Globalization;
using HtmlUi.Dom;
using HtmlUi.Layout;
using HtmlUi.Paint;

namespace HtmlUi.Engine;

/// <summary>Editing of one text field, from the moment it gets the focus until it loses it.</summary>
internal sealed class TextField
{
    private const double BlinkSeconds = 0.53;
    private const float CaretMargin = 2f;

    private readonly TextEditor editor;
    private string committed;
    private double shownSince = double.NaN;
    private bool isScrollPending = true;
    private bool isCommitting;
    private string? pendingValue;
    private int externalWrites;
    private bool hasUncommittedEdit;

    /// <summary>Starts editing; existing text is selected, as browsers do on focus.</summary>
    public TextField(Element element)
    {
        Element = element;
        bool isNumber = FormControls.IsNumber(element);
        editor = new TextEditor
        {
            Multiline = FormControls.IsTextArea(element),
            MaxLength = MaxLengthOf(element),
            Accepts = isNumber ? static c => char.IsAsciiDigit(c) || c is '.' or '-' : null,
            AcceptsText = isNumber ? NumberText.IsStart : null,
        };
        editor.SetText(Value);
        committed = editor.Text;
        editor.SelectAll();
        Show();
    }

    /// <summary>The field being edited.</summary>
    public Element Element { get; }

    /// <summary>The selected text; passwords cannot be copied.</summary>
    public string SelectedText => FormControls.IsPassword(Element) ? "" : editor.SelectedText;

    /// <summary>Attribute value of the field (the text content for a text area).</summary>
    private string Value => FormControls.IsTextArea(Element) ? Element.TextContent : Element.GetAttribute("value") ?? "";

    /// <summary>Inserts typed/pasted text (filtered by the field kind).</summary>
    public void Type(string text)
    {
        bool changed = Apply(editor.Insert(text));
        if (changed) hasUncommittedEdit = true;
    }

    /// <summary>Keyboard edit command: caret moves, Home/End, SelectAll, deletes.</summary>
    public void Press(EditKey key, bool select, bool word)
    {
        switch (key)
        {
            case EditKey.Left: editor.MoveBy(-1, word, select); break;
            case EditKey.Right: editor.MoveBy(1, word, select); break;
            case EditKey.Home: editor.MoveTo(0, select); break;
            case EditKey.End: editor.MoveTo(editor.Text.Length, select); break;
            case EditKey.SelectAll: editor.SelectAll(); break;
            case EditKey.Backspace: if (Apply(editor.DeleteBackward(word))) hasUncommittedEdit = true; return;
            case EditKey.Delete: if (Apply(editor.DeleteForward(word))) hasUncommittedEdit = true; return;
            case EditKey.Undo: if (Apply(editor.Undo())) hasUncommittedEdit = true; return;
            case EditKey.Redo: if (Apply(editor.Redo())) hasUncommittedEdit = true; return;
        }
        Show();
    }

    /// <summary>Puts the caret at a place in the box, or extends the selection to it.</summary>
    public void PointTo(float localX, float localY, bool select)
    {
        if (Element.GetBox() is not { } box) return;
        editor.MoveTo(TextFieldMetrics.IndexAt(box, localX + box.ScrollX, localY + box.ScrollY), select);
        Show();
    }

    /// <summary>Selects the word at a place in the box, for a double click.</summary>
    public void PointToWord(float localX, float localY = 0f)
    {
        if (Element.GetBox() is not { } box) return;
        editor.SelectWord(TextFieldMetrics.IndexAt(box, localX + box.ScrollX, localY + box.ScrollY));
        Show();
    }

    /// <summary>
    /// Finishes a number and sends a change event when the text differs from the one at the last commit.
    /// A commit started from inside its own change handler is dropped: the outer dispatch is still running,
    /// and letting it re-enter would loop on the formatted value the handler writes back.
    /// </summary>
    public void Commit()
    {
        if (isCommitting || editor.Text == committed) return;
        isCommitting = true;
        try
        {
            if (FormControls.IsNumber(Element) && NumberText.Finish(Element, editor.Text) is var finished && finished != editor.Text)
            {
                editor.SetText(finished);
                Element.SetAttribute("value", finished);
                Element.DispatchEvent(new UiEvent("input"));
            }
            if (editor.Text == committed) { hasUncommittedEdit = false; return; }
            committed = editor.Text;
            hasUncommittedEdit = false;
            Element.DispatchEvent(new UiEvent("change"));
        }
        finally
        {
            isCommitting = false;
        }
    }

    /// <summary>Ends editing: clears the painted selection and commits.</summary>
    /// <remarks>An external value written while editing is adopted only now, so it cannot reset the committed baseline mid-edit.</remarks>
    public void End()
    {
        Element.SetSelection(null);
        try { Commit(); }
        finally
        {
            // A throwing change/input handler must not lose the deferred external write.
            if (pendingValue != null)
            {
                editor.SetText(pendingValue);
                committed = editor.Text;
                pendingValue = null;
            }
        }
    }

    /// <summary>Blinks the caret, takes over a value set from outside and keeps the caret in view. Call after each layout.</summary>
    /// <remarks>
    /// Takes over an external <c>value</c> write at most once per edit, and never as the committed baseline while
    /// the player has uncommitted typed text (an <c>input</c> handler reformatting must not swallow the
    /// <c>change</c>). A panel that rewrites every field from its change handler keeps producing a formatted
    /// value that differs from the typed text, and adopting each one resets the baseline, so the next commit
    /// fires change again and the page never rests. Later writes are held until <see cref="End"/> and reported
    /// once as HTML010.
    /// </remarks>
    public void Update(double time)
    {
        if (Value != editor.Text)
        {
            if (externalWrites == 0 && !hasUncommittedEdit)
            {
                editor.SetText(Value);
                committed = editor.Text;
                externalWrites++;
                Show();
            }
            else if (externalWrites == 0)
            {
                // The player has typed something not yet committed, and a handler rewrote the value
                // (input reformatting). Adopting it as the baseline would swallow the change event;
                // keep the typed text as the editor content and remember the rewrite as pending,
                // so Commit still fires once with the editor text.
                pendingValue = Value;
                externalWrites++;
            }
            else
            {
                pendingValue = Value;
                if (externalWrites == 1)
                {
                    externalWrites++;
                    Element.OwnerDocument.Diagnostics.Warn("HTML010", $"the value of field '{Describe()}' is rewritten from outside while it is being edited; only the first rewrite is taken over, later ones wait until the field is left",
                        "do not write back into the field being edited from its change handler; re-sync the other fields outside the event",
                        "", Element.SourceLine, Element.SourceColumn);
                }
            }
        }
        if (isScrollPending) ScrollToCaret();
        if (double.IsNaN(shownSince)) shownSince = time;
        bool isShown = Math.Floor((time - shownSince) / BlinkSeconds) % 2 == 0;
        Element.SetSelection(new TextSelection(editor.Start, editor.End, editor.Caret, isShown));
    }

    /// <summary>Names the field for diagnostics: its id, else its tag and source position.</summary>
    private string Describe() => Element.Id.Length > 0 ? Element.Id : $"<{Element.TagName}> at line {Element.SourceLine}";

    /// <summary>Writes a changed editor text back (attribute for inputs, text content for text areas) and fires input.</summary>
    private bool Apply(bool changed)
    {
        if (changed)
        {
            if (FormControls.IsTextArea(Element))
            {
                Element.TextContent = editor.Text;
                if (Element.GetAttribute("value") != null) Element.SetAttribute("value", editor.Text);
            }
            else Element.SetAttribute("value", editor.Text);
        }
        Show();
        if (changed) Element.DispatchEvent(new UiEvent("input"));
        return changed;
    }

    /// <summary>The caret is visible right after every action.</summary>
    private void Show()
    {
        shownSince = double.NaN;
        isScrollPending = true;
        Element.SetSelection(new TextSelection(editor.Start, editor.End, editor.Caret, true));
    }

    /// <summary>Scrolls the field until the caret is inside its padding box (both axes for a text area).</summary>
    private void ScrollToCaret()
    {
        if (Element.GetBox() is not { } box) return;
        isScrollPending = false;
        bool moved = false;
        float caret = TextFieldMetrics.XOf(box, editor.Caret), left = box.Border.Left + box.Padding.Left, right = box.Width - box.Border.Right - box.Padding.Right - CaretMargin;
        float scrollX = Math.Clamp(box.ScrollX, Math.Max(caret - right, 0f), Math.Max(caret - left, 0f));
        if (scrollX != box.ScrollX) { box.ScrollX = scrollX; moved = true; }
        if (FormControls.IsTextArea(Element))
        {
            var (caretY, caretH) = TextFieldMetrics.LineOfCaret(box, editor.Caret);
            float top = box.Border.Top + box.Padding.Top, bottom = box.Height - box.Border.Bottom - box.Padding.Bottom - CaretMargin;
            float scrollY = Math.Clamp(box.ScrollY, Math.Max(caretY + caretH - bottom, 0f), Math.Max(caretY - top, 0f));
            if (scrollY != box.ScrollY) { box.ScrollY = scrollY; moved = true; }
        }
        if (moved) Element.OwnerDocument.Invalidate(DirtyKind.Paint);
    }

    /// <summary>maxlength attribute as a non-negative count, else unlimited. Malformed (including negative) means unlimited.</summary>
    private static int MaxLengthOf(Element element)
        => int.TryParse(element.GetAttribute("maxlength"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int length) && length >= 0 ? length : int.MaxValue;
}
