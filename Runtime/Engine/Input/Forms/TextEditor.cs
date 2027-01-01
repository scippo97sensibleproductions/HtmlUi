#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Engine;

/// <summary>One line of text with a caret and a selection. Positions are UTF-16 offsets and never split a surrogate pair.</summary>
internal sealed class TextEditor
{
    /// <summary>Current text.</summary>
    public string Text { get; private set; } = "";

    /// <summary>Caret offset (UTF-16), never inside a surrogate pair.</summary>
    public int Caret { get; private set; }

    /// <summary>The other end of the selection; at the caret when nothing is selected.</summary>
    public int Anchor { get; private set; }

    /// <summary>Maximum accepted length in UTF-16 code units.</summary>
    public int MaxLength { get; init; } = int.MaxValue;

    /// <summary>Which characters can be typed; null for all.</summary>
    public Func<char, bool>? Accepts { get; init; }

    /// <summary>Which texts can come out of typing; null for all.</summary>
    public Func<string, bool>? AcceptsText { get; init; }

    /// <summary>True for a multi-line field: line breaks are kept and caret moves cross lines.</summary>
    public bool Multiline { get; init; }

    private const int MaxHistory = 100;
    private readonly List<(string Text, int Caret, int Anchor)> undoStack = [];
    private readonly List<(string Text, int Caret, int Anchor)> redoStack = [];

    /// <summary>Selection start (left).</summary>
    public int Start => Math.Min(Caret, Anchor);

    /// <summary>Selection end (right).</summary>
    public int End => Math.Max(Caret, Anchor);

    /// <summary>True when caret and anchor differ.</summary>
    public bool HasSelection => Caret != Anchor;

    /// <summary>Selected substring.</summary>
    public string SelectedText => Text[Start..End];

    /// <summary>Replaces everything as it is and puts the caret at the end; the same text changes nothing.</summary>
    public void SetText(string text)
    {
        text ??= "";
        if (Text == text) return;
        Text = text;
        Caret = Anchor = text.Length;
        undoStack.Clear();
        redoStack.Clear();
    }

    /// <summary>Restores the text and caret from before the last edit; false when there is nothing to undo.</summary>
    public bool Undo()
    {
        if (undoStack.Count == 0) return false;
        Push(redoStack, Snapshot());
        Restore(Pop(undoStack));
        return true;
    }

    /// <summary>Re-applies the last undone edit; false when there is nothing to redo.</summary>
    public bool Redo()
    {
        if (redoStack.Count == 0) return false;
        Push(undoStack, Snapshot());
        Restore(Pop(redoStack));
        return true;
    }

    private (string Text, int Caret, int Anchor) Snapshot() => (Text, Caret, Anchor);

    private void Restore((string Text, int Caret, int Anchor) state) => (Text, Caret, Anchor) = state;

    private static void Push(List<(string Text, int Caret, int Anchor)> stack, (string Text, int Caret, int Anchor) state)
    {
        stack.Add(state);
        if (stack.Count > MaxHistory) stack.RemoveAt(0);
    }

    private static (string Text, int Caret, int Anchor) Pop(List<(string Text, int Caret, int Anchor)> stack)
    {
        var state = stack[^1];
        stack.RemoveAt(stack.Count - 1);
        return state;
    }

    /// <summary>Puts text in place of the selection, without line breaks and whatever else is not accepted. False when nothing changed.</summary>
    public bool Insert(string text)
    {
        string accepted = string.Concat(Array.FindAll((text ?? "").ToCharArray(), c => (Multiline && c == '\n' || !char.IsControl(c)) && Accepts?.Invoke(c) != false));
        int room = Math.Max(MaxLength - (Text.Length - (End - Start)), 0);
        if (accepted.Length > room) accepted = accepted[..OutsidePair(accepted, room)];
        if (accepted.Length == 0 || AcceptsText?.Invoke(With(Start, End, accepted)) == false) return false;
        return Replace(Start, End, accepted);
    }

    /// <summary>Deletes selection, else one character or word backwards.</summary>
    public bool DeleteBackward(bool word)
        => HasSelection ? Replace(Start, End, "") : Replace(word ? TextBoundaries.PreviousWord(Text, Caret) : TextBoundaries.Previous(Text, Caret), Caret, "");

    /// <summary>Deletes selection, else one character or word forwards.</summary>
    public bool DeleteForward(bool word)
        => HasSelection ? Replace(Start, End, "") : Replace(Caret, word ? TextBoundaries.NextWord(Text, Caret) : TextBoundaries.Next(Text, Caret), "");

    /// <summary>Places the caret (clamped, pair-safe); collapses the selection unless extending.</summary>
    public void MoveTo(int index, bool select)
    {
        Caret = OutsidePair(Text, Math.Clamp(index, 0, Text.Length));
        if (!select) Anchor = Caret;
    }

    /// <summary>One character or word to the left (-1) or right (1). A selection that is not extended only collapses to that side.</summary>
    public void MoveBy(int direction, bool word, bool select)
    {
        if (HasSelection && !select) MoveTo(direction < 0 ? Start : End, false);
        else if (direction < 0) MoveTo(word ? TextBoundaries.PreviousWord(Text, Caret) : TextBoundaries.Previous(Text, Caret), select);
        else MoveTo(word ? TextBoundaries.NextWord(Text, Caret) : TextBoundaries.Next(Text, Caret), select);
    }

    public void SelectAll() => (Anchor, Caret) = (0, Text.Length);

    /// <summary>Selects the word around a position, for a double click.</summary>
    public void SelectWord(int index)
    {
        if (Text.Length == 0) return;
        index = Math.Clamp(index, 0, Text.Length - 1);
        (Anchor, Caret) = (TextBoundaries.StartOfRun(Text, index), TextBoundaries.EndOfRun(Text, index));
    }

    private string With(int start, int end, string text) => string.Concat(Text.AsSpan(0, start), text, Text.AsSpan(end));

    /// <summary>Splices text over a range and collapses the caret behind it.</summary>
    private bool Replace(int start, int end, string text)
    {
        string result = With(start, end, text);
        if (result == Text) { Caret = Anchor = start + text.Length; return false; }
        Push(undoStack, Snapshot());
        redoStack.Clear();
        Caret = Anchor = start + text.Length;
        Text = result;
        return true;
    }

    /// <summary>Steps an index out of the middle of a surrogate pair (to its start).</summary>
    private static int OutsidePair(string text, int index)
        => index > 0 && index < text.Length && char.IsSurrogatePair(text[index - 1], text[index]) ? index - 1 : index;
}
