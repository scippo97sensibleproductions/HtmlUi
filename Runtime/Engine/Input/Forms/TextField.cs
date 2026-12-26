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

    /// <summary>Starts editing; existing text is selected, as browsers do on focus.</summary>
    public TextField(Element element)
    {
        Element = element;
        bool isNumber = FormControls.IsNumber(element);
        editor = new TextEditor
        {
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

    /// <summary>Attribute value of the field.</summary>
    private string Value => Element.GetAttribute("value") ?? "";

    /// <summary>Inserts typed/pasted text (filtered by the field kind).</summary>
    public void Type(string text) => Apply(editor.Insert(text));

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
            case EditKey.Backspace: Apply(editor.DeleteBackward(word)); return;
            case EditKey.Delete: Apply(editor.DeleteForward(word)); return;
        }
        Show();
    }

    /// <summary>Puts the caret at a place in the box, or extends the selection to it.</summary>
    public void PointTo(float localX, bool select)
    {
        if (Element.GetBox() is not { } box) return;
        editor.MoveTo(TextFieldMetrics.IndexAt(box, localX + box.ScrollX), select);
        Show();
    }

    /// <summary>Finishes a number and sends a change event when the text differs from the one at the last commit.</summary>
    public void Commit()
    {
        if (editor.Text == committed) return;
        if (FormControls.IsNumber(Element) && NumberText.Finish(Element, editor.Text) is var finished && finished != editor.Text)
        {
            editor.SetText(finished);
            Element.SetAttribute("value", finished);
            Element.DispatchEvent(new UiEvent("input"));
        }
        if (editor.Text == committed) return;
        committed = editor.Text;
        Element.DispatchEvent(new UiEvent("change"));
    }

    /// <summary>Ends editing: clears the painted selection and commits.</summary>
    public void End()
    {
        Element.SetSelection(null);
        Commit();
    }

    /// <summary>Blinks the caret, takes over a value set from outside and keeps the caret in view. Call after each layout.</summary>
    public void Update(double time)
    {
        if (Value != editor.Text)
        {
            editor.SetText(Value);
            committed = editor.Text;
            Show();
        }
        if (isScrollPending) ScrollToCaret();
        if (double.IsNaN(shownSince)) shownSince = time;
        bool isShown = Math.Floor((time - shownSince) / BlinkSeconds) % 2 == 0;
        Element.SetSelection(new TextSelection(editor.Start, editor.End, editor.Caret, isShown));
    }

    /// <summary>Writes a changed editor text back to the attribute and fires input.</summary>
    private void Apply(bool changed)
    {
        if (changed) Element.SetAttribute("value", editor.Text);
        Show();
        if (changed) Element.DispatchEvent(new UiEvent("input"));
    }

    /// <summary>The caret is visible right after every action.</summary>
    private void Show()
    {
        shownSince = double.NaN;
        isScrollPending = true;
        Element.SetSelection(new TextSelection(editor.Start, editor.End, editor.Caret, true));
    }

    /// <summary>Scrolls the field horizontally until the caret is inside its padding box.</summary>
    private void ScrollToCaret()
    {
        if (Element.GetBox() is not { } box) return;
        isScrollPending = false;
        float caret = TextFieldMetrics.XOf(box, editor.Caret), left = box.Border.Left + box.Padding.Left, right = box.Width - box.Border.Right - box.Padding.Right - CaretMargin;
        float scroll = Math.Clamp(box.ScrollX, Math.Max(caret - right, 0f), Math.Max(caret - left, 0f));
        if (scroll == box.ScrollX) return;
        box.ScrollX = scroll;
        Element.OwnerDocument.Invalidate(DirtyFlags.Paint);
    }

    /// <summary>maxlength attribute as a non-negative count, else unlimited.</summary>
    private static int MaxLengthOf(Element element)
        => int.TryParse(element.GetAttribute("maxlength"), NumberStyles.None, CultureInfo.InvariantCulture, out int length) ? length : int.MaxValue;
}
