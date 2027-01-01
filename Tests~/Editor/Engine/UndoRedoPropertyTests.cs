using System;
using System.Collections.Generic;
using HtmlUi.Engine;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>Undo/redo as a state machine: random edit sequences must round-trip (property-based, seeded).</summary>
[TestFixture]
internal sealed class UndoRedoPropertyTests
{
    private static readonly string[] Pieces = ["a", "bc", " ", "xyz", "12", "!", "\n"];

    [Test]
    public void RandomEditsSurviveUndoAllAndRedoAll()
    {
        for (int seed = 1; seed <= 25; seed++)
        {
            var random = new SeededRandom(seed * 7919);
            var editor = new TextEditor { Multiline = true };
            editor.SetText("start");
            var states = new List<string> { editor.Text };
            for (int step = 0; step < 60; step++)
            {
                switch (random.Next(5))
                {
                    case 0: editor.Insert(Pieces[random.Next(Pieces.Length)]); break;
                    case 1: editor.DeleteBackward(word: false); break;
                    case 2: editor.DeleteForward(word: random.Next(2) == 0); break;
                    case 3: editor.MoveTo(random.Next(editor.Text.Length + 1), select: random.Next(2) == 0); editor.Insert(Pieces[random.Next(Pieces.Length)]); break;
                    default: editor.SelectAll(); editor.Insert(Pieces[random.Next(Pieces.Length)]); break;
                }
                if (editor.Text != states[^1]) states.Add(editor.Text);
                AssertValid(editor, $"seed {seed} step {step}");
            }
            string final = editor.Text;
            int undos = 0;
            while (editor.Undo()) { undos++; AssertValid(editor, $"undo seed {seed}"); }
            Assert.That(editor.Text, Is.EqualTo("start"), $"seed {seed}");
            Assert.That(undos, Is.GreaterThan(0), $"seed {seed} made no edits");

            int redos = 0;
            while (editor.Redo()) { redos++; AssertValid(editor, $"redo seed {seed}"); }
            Assert.That(editor.Text, Is.EqualTo(final), $"seed {seed}");
            Assert.That(redos, Is.EqualTo(undos), $"seed {seed}");
        }
    }

    [Test]
    public void NewEditAfterUndoClearsRedo()
    {
        var editor = new TextEditor();
        editor.SetText("a");
        editor.Insert("b");
        editor.Insert("c");
        Assert.That(editor.Undo(), Is.True);
        Assert.That(editor.Text, Is.EqualTo("ab"));
        editor.Insert("X");
        Assert.That(editor.Redo(), Is.False, "redo must be cleared by a new edit");
        Assert.That(editor.Text, Is.EqualTo("abX"));
        Assert.That(editor.Undo(), Is.True);
        Assert.That(editor.Text, Is.EqualTo("ab"));
        Assert.That(editor.Redo(), Is.True);
        Assert.That(editor.Text, Is.EqualTo("abX"));
    }

    [Test]
    public void UndoOnEmptyHistoryAndRedoAtTipAreNoOps()
    {
        var editor = new TextEditor();
        editor.SetText("x");
        Assert.That(editor.Undo(), Is.False);
        Assert.That(editor.Redo(), Is.False);
        Assert.That(editor.Text, Is.EqualTo("x"));
        editor.Insert("y");
        Assert.That(editor.Redo(), Is.False);
        Assert.That(editor.Text, Is.EqualTo("xy"));
    }

    [Test]
    public void SetTextResetsHistory()
    {
        var editor = new TextEditor();
        editor.SetText("a");
        editor.Insert("b");
        editor.SetText("fresh");
        Assert.That(editor.Undo(), Is.False);
        Assert.That(editor.Text, Is.EqualTo("fresh"));
    }

    [Test]
    public void UndoRestoresCaretAndSelection()
    {
        var editor = new TextEditor();
        editor.SetText("hello world");
        editor.MoveTo(5, select: false);
        editor.Insert("!");
        int caret = editor.Caret;
        Assert.That(editor.Text, Is.EqualTo("hello! world"));
        Assert.That(editor.Undo(), Is.True);
        Assert.That(editor.Text, Is.EqualTo("hello world"));
        Assert.That(editor.Caret, Is.EqualTo(5));
        Assert.That(editor.Redo(), Is.True);
        Assert.That(editor.Text, Is.EqualTo("hello! world"));
        Assert.That(editor.Caret, Is.EqualTo(caret));
    }

    private static void AssertValid(TextEditor editor, string context)
    {
        Assert.That(editor.Caret, Is.InRange(0, editor.Text.Length), context);
        Assert.That(editor.Anchor, Is.InRange(0, editor.Text.Length), context);
    }
}
