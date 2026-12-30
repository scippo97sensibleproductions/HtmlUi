using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HtmlUi.Engine;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>Editing one line of text: grapheme and word steps, selection rules, limits, and seeded chaos.</summary>
[TestFixture]
internal sealed class TextEditorTests
{
    /// <summary>Editor.</summary>
    private static TextEditor Editor(string text, int maxLength = int.MaxValue, Func<char, bool> accepts = null)
    {
        var editor = new TextEditor { MaxLength = maxLength, Accepts = accepts };
        editor.SetText(text);
        return editor;
    }

    /// <summary>Assert valid.</summary>
    private static void AssertValid(TextEditor editor, string context = "")
    {
        Assert.That(editor.Caret, Is.InRange(0, editor.Text.Length), context);
        Assert.That(editor.Anchor, Is.InRange(0, editor.Text.Length), context);
        AssertCaretNotInPair(editor.Text, editor.Caret, context);
        AssertCaretNotInPair(editor.Text, editor.Anchor, context);
    }

    /// <summary>Assert caret not in pair.</summary>
    private static void AssertCaretNotInPair(string text, int index, string context)
    {
        if (index > 0 && index < text.Length
            && char.IsHighSurrogate(text[index - 1]) && char.IsLowSurrogate(text[index]))
            Assert.Fail("position " + index + " splits a surrogate pair: " + context + " text=" + Describe(text));
    }

    /// <summary>Describe.</summary>
    private static string Describe(string value)
    {
        var builder = new StringBuilder();
        foreach (char c in value)
        {
            if (c < 32 || c > 126) builder.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
            else builder.Append(c);
        }
        return builder.ToString();
    }

    // ---- Next / Previous: one user-perceived character at a time ----

    [Test]
    public void NextAsciiStepsOneChar()
    {
        Assert.That(TextBoundaries.Next("ab", 0), Is.EqualTo(1));
        Assert.That(TextBoundaries.Next("ab", 1), Is.EqualTo(2));
        Assert.That(TextBoundaries.Next("ab", 2), Is.EqualTo(2));
    }

    /// <summary>Next emoji with modifier is one step.</summary>
    [Test]
    public void NextEmojiWithModifierIsOneStep()
    {
        // 👍🏽 = U+1F44D U+1F3FD: four UTF-16 units, one text element.
        string text = "\U0001F44D\U0001F3FDx";
        Assert.That(TextBoundaries.Next(text, 0), Is.EqualTo(4));
        Assert.That(TextBoundaries.Next(text, 4), Is.EqualTo(5));
        Assert.That(TextBoundaries.Next(text, 5), Is.EqualTo(5));
    }

    /// <summary>Previous emoji with modifier is one step.</summary>
    [Test]
    public void PreviousEmojiWithModifierIsOneStep()
    {
        string text = "x\U0001F44D\U0001F3FD";
        Assert.That(TextBoundaries.Previous(text, 5), Is.EqualTo(1));
        Assert.That(TextBoundaries.Previous(text, 1), Is.EqualTo(0));
        Assert.That(TextBoundaries.Previous(text, 0), Is.EqualTo(0));
    }

    /// <summary>Next combining accent is one step.</summary>
    [Test]
    public void NextCombiningAccentIsOneStep()
    {
        // "e" + combining acute U+0301: two UTF-16 units, one text element. "a" precedes it (asymmetric sides).
        string text = "ae\u0301b";
        Assert.That(TextBoundaries.Next(text, 1), Is.EqualTo(3));
        Assert.That(TextBoundaries.Next(text, 3), Is.EqualTo(4));
    }

    /// <summary>Previous combining accent is one step.</summary>
    [Test]
    public void PreviousCombiningAccentIsOneStep()
    {
        string text = "ae\u0301b";
        Assert.That(TextBoundaries.Previous(text, 4), Is.EqualTo(3));
        Assert.That(TextBoundaries.Previous(text, 3), Is.EqualTo(1));
    }

    /// <summary>Next from inside pair goes to its end and previous to its start.</summary>
    [Test]
    public void NextFromInsidePairGoesToItsEndAndPreviousToItsStart()
    {
        // A(0) 😀(1,2) Z(3): index 2 sits inside the pair.
        string text = "A\U0001F600Z";
        Assert.That(TextBoundaries.Next(text, 2), Is.EqualTo(3));
        Assert.That(TextBoundaries.Previous(text, 2), Is.EqualTo(1));
        Assert.That(TextBoundaries.Next(text, 1), Is.EqualTo(3));
        Assert.That(TextBoundaries.Previous(text, 3), Is.EqualTo(1));
    }

    /// <summary>Next previous negative and huge indices clamp.</summary>
    [Test]
    public void NextPreviousNegativeAndHugeIndicesClamp()
    {
        Assert.That(TextBoundaries.Next("ab", 1000000000), Is.EqualTo(2));
        Assert.That(TextBoundaries.Previous("ab", -7), Is.EqualTo(0));
        Assert.That(TextBoundaries.Previous("ab", 1000000000), Is.EqualTo(1));
        Assert.That(TextBoundaries.NextWord("a b", 1000000000), Is.EqualTo(3));
        Assert.That(TextBoundaries.PreviousWord("a b", -1), Is.EqualTo(0));
    }

    // ---- Word boundaries ----

    [Test]
    public void NextWordSkipsWordThenSpaces()
    {
        // "hello world": next word from 0 lands past the space after "hello".
        Assert.That(TextBoundaries.NextWord("hello world", 0), Is.EqualTo(6));
        Assert.That(TextBoundaries.NextWord("hello world", 5), Is.EqualTo(6));
        Assert.That(TextBoundaries.NextWord("hello world", 6), Is.EqualTo(11));
        Assert.That(TextBoundaries.NextWord("hello world", 11), Is.EqualTo(11));
    }

    /// <summary>Previous word skips spaces then word.</summary>
    [Test]
    public void PreviousWordSkipsSpacesThenWord()
    {
        Assert.That(TextBoundaries.PreviousWord("hello world", 11), Is.EqualTo(6));
        Assert.That(TextBoundaries.PreviousWord("hello world", 6), Is.EqualTo(0));
        Assert.That(TextBoundaries.PreviousWord("hello world", 0), Is.EqualTo(0));
        Assert.That(TextBoundaries.PreviousWord("hello world", 5), Is.EqualTo(0));
    }

    /// <summary>Next word run of punctuation is one run.</summary>
    [Test]
    public void NextWordRunOfPunctuationIsOneRun()
    {
        // "a++b": from 1 the "++" run is one step to 3, then the word "b" to 4.
        Assert.That(TextBoundaries.NextWord("a++b", 1), Is.EqualTo(3));
        Assert.That(TextBoundaries.NextWord("a++b", 3), Is.EqualTo(4));
        Assert.That(TextBoundaries.PreviousWord("a++b", 4), Is.EqualTo(3));
        Assert.That(TextBoundaries.PreviousWord("a++b", 3), Is.EqualTo(1));
    }

    /// <summary>Word runs underscore and digits are word characters.</summary>
    [Test]
    public void WordRunsUnderscoreAndDigitsAreWordCharacters()
    {
        Assert.That(TextBoundaries.NextWord("x_9 y", 0), Is.EqualTo(4));
        Assert.That(TextBoundaries.PreviousWord("x_9 y", 4), Is.EqualTo(0));
        Assert.That(TextBoundaries.NextWord("42 z", 0), Is.EqualTo(3));
    }

    /// <summary>Next word from spaces skips only spaces to next run start.</summary>
    [Test]
    public void NextWordFromSpacesSkipsOnlySpacesToNextRunStart()
    {
        // "ab   cd": from inside the spaces (index 3) the next word jump lands at the start of "cd" (5).
        Assert.That(TextBoundaries.NextWord("ab   cd", 3), Is.EqualTo(5));
        Assert.That(TextBoundaries.PreviousWord("ab   cd", 4), Is.EqualTo(0));
    }

    /// <summary>Next word ends stay at ends.</summary>
    [Test]
    public void NextWordEndsStayAtEnds()
    {
        Assert.That(TextBoundaries.NextWord("ab", 2), Is.EqualTo(2));
        Assert.That(TextBoundaries.PreviousWord("ab", 0), Is.EqualTo(0));
        Assert.That(TextBoundaries.NextWord("   ", 0), Is.EqualTo(3));
        Assert.That(TextBoundaries.PreviousWord("   ", 3), Is.EqualTo(0));
    }

    // ---- SetText ----

    [Test]
    public void SetTextDifferentTextPutsCaretAtEnd()
    {
        TextEditor editor = Editor("abc");
        editor.MoveTo(1, false);
        editor.SetText("hello");
        Assert.That(editor.Text, Is.EqualTo("hello"));
        Assert.That(editor.Caret, Is.EqualTo(5));
        Assert.That(editor.Anchor, Is.EqualTo(5));
    }

    /// <summary>Set text same text keeps position and selection.</summary>
    [Test]
    public void SetTextSameTextKeepsPositionAndSelection()
    {
        TextEditor editor = Editor("abc");
        editor.MoveTo(0, false);
        editor.MoveTo(2, true);
        editor.SetText("abc");
        Assert.That(editor.Caret, Is.EqualTo(2));
        Assert.That(editor.Anchor, Is.EqualTo(0));
        Assert.That(editor.SelectedText, Is.EqualTo("ab"));
    }

    /// <summary>Set text null means empty.</summary>
    [Test]
    public void SetTextNullMeansEmpty()
    {
        TextEditor editor = Editor("abc");
        editor.SetText(null);
        Assert.That(editor.Text, Is.EqualTo(string.Empty));
        Assert.That(editor.Caret, Is.EqualTo(0));
        Assert.That(editor.Anchor, Is.EqualTo(0));
    }

    /// <summary>Set text is not filtered and not cut.</summary>
    [Test]
    public void SetTextIsNotFilteredAndNotCut()
    {
        TextEditor editor = Editor("a\nbcdef", 3, char.IsDigit);
        Assert.That(editor.Text, Is.EqualTo("a\nbcdef"));
        Assert.That(editor.Text.Length, Is.EqualTo(7));
    }

    // ---- Selection basics ----

    [Test]
    public void SelectionRightToLeftCaretBelowAnchor()
    {
        TextEditor editor = Editor("abcd");
        editor.MoveTo(4, false);
        editor.MoveTo(1, true);
        Assert.That(editor.HasSelection, Is.True);
        Assert.That(editor.Start, Is.EqualTo(1));
        Assert.That(editor.End, Is.EqualTo(4));
        Assert.That(editor.SelectedText, Is.EqualTo("bcd"));
        Assert.That(editor.Caret, Is.LessThan(editor.Anchor));
    }

    /// <summary>Selection none when caret equals anchor.</summary>
    [Test]
    public void SelectionNoneWhenCaretEqualsAnchor()
    {
        TextEditor editor = Editor("abcd");
        Assert.That(editor.HasSelection, Is.False);
        Assert.That(editor.SelectedText, Is.EqualTo(string.Empty));
        Assert.That(editor.Start, Is.EqualTo(editor.End));
    }

    /// <summary>Select all selects everything caret at end.</summary>
    [Test]
    public void SelectAllSelectsEverythingCaretAtEnd()
    {
        TextEditor editor = Editor("abc");
        editor.MoveTo(1, false);
        editor.SelectAll();
        Assert.That(editor.Anchor, Is.EqualTo(0));
        Assert.That(editor.Caret, Is.EqualTo(3));
        Assert.That(editor.SelectedText, Is.EqualTo("abc"));
    }

    /// <summary>Select word selects the word around index.</summary>
    [Test]
    public void SelectWordSelectsTheWordAroundIndex()
    {
        TextEditor editor = Editor("hello world");
        editor.SelectWord(8);
        Assert.That(editor.Anchor, Is.EqualTo(6));
        Assert.That(editor.Caret, Is.EqualTo(11));
        Assert.That(editor.SelectedText, Is.EqualTo("world"));
    }

    /// <summary>Select word punctuation run and space index.</summary>
    [Test]
    public void SelectWordPunctuationRunAndSpaceIndex()
    {
        TextEditor editor = Editor("a++b c");
        editor.SelectWord(1);
        Assert.That(editor.SelectedText, Is.EqualTo("++"));
        editor.SelectWord(5);
        Assert.That(editor.SelectedText, Is.EqualTo("c"));
        editor.SelectWord(4);
        Assert.That(editor.SelectedText, Is.EqualTo(" "));
    }

    /// <summary>Select word at end clamps into text.</summary>
    [Test]
    public void SelectWordAtEndClampsIntoText()
    {
        TextEditor editor = Editor("abc");
        editor.SelectWord(3);
        Assert.That(editor.SelectedText, Is.EqualTo("abc"));
        Assert.That(editor.Caret, Is.EqualTo(3));
    }

    // ---- Insert ----

    [Test]
    public void InsertAtCaretReplacesNothingAndMovesCaretPastInserted()
    {
        TextEditor editor = Editor("ac");
        editor.MoveTo(1, false);
        Assert.That(editor.Insert("b"), Is.True);
        Assert.That(editor.Text, Is.EqualTo("abc"));
        Assert.That(editor.Caret, Is.EqualTo(2));
        Assert.That(editor.Anchor, Is.EqualTo(2));
    }

    /// <summary>Insert replaces selection.</summary>
    [Test]
    public void InsertReplacesSelection()
    {
        TextEditor editor = Editor("abcd");
        editor.MoveTo(1, false);
        editor.MoveTo(3, true);
        Assert.That(editor.Insert("XY"), Is.True);
        Assert.That(editor.Text, Is.EqualTo("aXYd"));
        Assert.That(editor.Caret, Is.EqualTo(3));
        Assert.That(editor.HasSelection, Is.False);
    }

    /// <summary>Insert drops control characters and line breaks.</summary>
    [Test]
    public void InsertDropsControlCharactersAndLineBreaks()
    {
        TextEditor editor = Editor("");
        Assert.That(editor.Insert("a\r\nb\tc"), Is.True);
        Assert.That(editor.Text, Is.EqualTo("abc"));
    }

    /// <summary>Insert filter digits only.</summary>
    [Test]
    public void InsertFilterDigitsOnly()
    {
        TextEditor editor = Editor("", accepts: char.IsDigit);
        Assert.That(editor.Insert("a1b2"), Is.True);
        Assert.That(editor.Text, Is.EqualTo("12"));
        Assert.That(editor.Insert("xy"), Is.False);
        Assert.That(editor.Text, Is.EqualTo("12"));
    }

    /// <summary>Insert paste with line breaks keeps one line.</summary>
    [Test]
    public void InsertPasteWithLineBreaksKeepsOneLine()
    {
        TextEditor editor = Editor("x");
        Assert.That(editor.Insert("line1\nline2\r\nline3"), Is.True);
        Assert.That(editor.Text, Is.EqualTo("xline1line2line3"));
        Assert.That(editor.Text.Contains('\n', StringComparison.Ordinal), Is.False);
    }

    /// <summary>Insert empty or all filtered changes nothing.</summary>
    [Test]
    public void InsertEmptyOrAllFilteredChangesNothing()
    {
        TextEditor editor = Editor("ab");
        editor.MoveTo(1, false);
        Assert.That(editor.Insert(""), Is.False);
        Assert.That(editor.Insert(null), Is.False);
        Assert.That(editor.Insert("\n\t"), Is.False);
        Assert.That(editor.Text, Is.EqualTo("ab"));
        Assert.That(editor.Caret, Is.EqualTo(1));
    }

    /// <summary>Insert max length with selection replaced cuts to fit.</summary>
    [Test]
    public void InsertMaxLengthWithSelectionReplacedCutsToFit()
    {
        // "abcd" (max 5), selection "bc" at 1..3, insert "XYZW": capacity is 5-(4-2)=3, so "XYZ" fits.
        TextEditor editor = Editor("abcd", maxLength: 5);
        editor.MoveTo(1, false);
        editor.MoveTo(3, true);
        Assert.That(editor.Insert("XYZW"), Is.True);
        Assert.That(editor.Text, Is.EqualTo("aXYZd"));
        Assert.That(editor.Text.Length, Is.EqualTo(5));
        Assert.That(editor.Caret, Is.EqualTo(4));
    }

    /// <summary>Insert max length refuses when full and no selection.</summary>
    [Test]
    public void InsertMaxLengthRefusesWhenFullAndNoSelection()
    {
        TextEditor editor = Editor("abc", maxLength: 3);
        Assert.That(editor.Insert("d"), Is.False);
        Assert.That(editor.Text, Is.EqualTo("abc"));
    }

    /// <summary>Insert never splits surrogate pair at cut.</summary>
    [Test]
    public void InsertNeverSplitsSurrogatePairAtCut()
    {
        // Emoji is 2 units; with room for 1 more unit nothing of it fits.
        TextEditor editor = Editor("ab", maxLength: 3);
        Assert.That(editor.Insert("\U0001F600x"), Is.False);
        Assert.That(editor.Text, Is.EqualTo("ab"));
        // Room for exactly the pair: it fits whole, the trailing x does not.
        TextEditor wide = Editor("ab", maxLength: 4);
        Assert.That(wide.Insert("\U0001F600x"), Is.True);
        Assert.That(wide.Text, Is.EqualTo("ab\U0001F600"));
        Assert.That(wide.Caret, Is.EqualTo(4));
    }

    /// <summary>Insert max length zero accepts nothing.</summary>
    [Test]
    public void InsertMaxLengthZeroAcceptsNothing()
    {
        TextEditor editor = Editor("", maxLength: 0);
        Assert.That(editor.Insert("a"), Is.False);
        Assert.That(editor.Text, Is.EqualTo(string.Empty));
    }

    // ---- Delete ----

    [Test]
    public void DeleteBackwardDeletesOneCharacterAtBothEnds()
    {
        TextEditor editor = Editor("ab");
        Assert.That(editor.DeleteBackward(false), Is.True);
        Assert.That(editor.Text, Is.EqualTo("a"));
        Assert.That(editor.Caret, Is.EqualTo(1));
        editor.MoveTo(0, false);
        Assert.That(editor.DeleteBackward(false), Is.False);
        Assert.That(editor.Text, Is.EqualTo("a"));
    }

    /// <summary>Delete forward deletes one character at both ends.</summary>
    [Test]
    public void DeleteForwardDeletesOneCharacterAtBothEnds()
    {
        TextEditor editor = Editor("ab");
        editor.MoveTo(0, false);
        Assert.That(editor.DeleteForward(false), Is.True);
        Assert.That(editor.Text, Is.EqualTo("b"));
        Assert.That(editor.Caret, Is.EqualTo(0));
        editor.MoveTo(1, false);
        Assert.That(editor.DeleteForward(false), Is.False);
        Assert.That(editor.Text, Is.EqualTo("b"));
    }

    /// <summary>Delete backward deletes whole emoji as one step.</summary>
    [Test]
    public void DeleteBackwardDeletesWholeEmojiAsOneStep()
    {
        // "a👍🏽": one backward delete removes the whole 4-unit emoji, not one unit at a time.
        TextEditor editor = Editor("a\U0001F44D\U0001F3FD");
        Assert.That(editor.DeleteBackward(false), Is.True);
        Assert.That(editor.Text, Is.EqualTo("a"));
        Assert.That(editor.Caret, Is.EqualTo(1));
    }

    /// <summary>Delete backward deletes combining sequence as one step.</summary>
    [Test]
    public void DeleteBackwardDeletesCombiningSequenceAsOneStep()
    {
        TextEditor editor = Editor("e\u0301x");
        editor.MoveTo(2, false);
        Assert.That(editor.DeleteBackward(false), Is.True);
        Assert.That(editor.Text, Is.EqualTo("x"));
    }

    /// <summary>Delete backward word deletes word and its trailing space step.</summary>
    [Test]
    public void DeleteBackwardWordDeletesWordAndItsTrailingSpaceStep()
    {
        TextEditor editor = Editor("hello world");
        Assert.That(editor.DeleteBackward(true), Is.True);
        Assert.That(editor.Text, Is.EqualTo("hello "));
        Assert.That(editor.Caret, Is.EqualTo(6));
    }

    /// <summary>Delete forward word deletes word and following space.</summary>
    [Test]
    public void DeleteForwardWordDeletesWordAndFollowingSpace()
    {
        TextEditor editor = Editor("hello world");
        editor.MoveTo(0, false);
        Assert.That(editor.DeleteForward(true), Is.True);
        Assert.That(editor.Text, Is.EqualTo("world"));
        Assert.That(editor.Caret, Is.EqualTo(0));
    }

    /// <summary>Delete with selection deletes selection regardless of word flag.</summary>
    [Test]
    public void DeleteWithSelectionDeletesSelectionRegardlessOfWordFlag()
    {
        TextEditor backward = Editor("abcd");
        backward.SelectAll();
        Assert.That(backward.DeleteBackward(true), Is.True);
        Assert.That(backward.Text, Is.EqualTo(string.Empty));
        Assert.That(backward.Caret, Is.EqualTo(0));

        TextEditor forward = Editor("abcd");
        forward.MoveTo(3, false);
        forward.MoveTo(1, true);
        Assert.That(forward.DeleteForward(false), Is.True);
        Assert.That(forward.Text, Is.EqualTo("ad"));
        Assert.That(forward.Caret, Is.EqualTo(1));
        Assert.That(forward.HasSelection, Is.False);
    }

    /// <summary>Delete on empty text changes nothing.</summary>
    [Test]
    public void DeleteOnEmptyTextChangesNothing()
    {
        TextEditor editor = Editor("");
        Assert.That(editor.DeleteBackward(false), Is.False);
        Assert.That(editor.DeleteForward(true), Is.False);
        Assert.That(editor.Text, Is.EqualTo(string.Empty));
    }

    // ---- Move ----

    [Test]
    public void MoveToClampsAndNeverLandsInsidePair()
    {
        // "A😀Z": units 0, pair at 1..2, Z at 3.
        TextEditor editor = Editor("A\U0001F600Z");
        editor.MoveTo(-5, false);
        Assert.That(editor.Caret, Is.EqualTo(0));
        editor.MoveTo(1000000000, false);
        Assert.That(editor.Caret, Is.EqualTo(4));
        editor.MoveTo(2, false);
        Assert.That(editor.Caret, Is.EqualTo(1));
        AssertValid(editor);
    }

    /// <summary>Move to select keeps anchor otherwise collapses.</summary>
    [Test]
    public void MoveToSelectKeepsAnchorOtherwiseCollapses()
    {
        TextEditor editor = Editor("abcd");
        editor.MoveTo(4, false);
        editor.MoveTo(2, true);
        Assert.That(editor.Anchor, Is.EqualTo(4));
        Assert.That(editor.SelectedText, Is.EqualTo("cd"));
        editor.MoveTo(1, false);
        Assert.That(editor.Anchor, Is.EqualTo(1));
        Assert.That(editor.HasSelection, Is.False);
    }

    /// <summary>Move by character steps over emoji as one.</summary>
    [Test]
    public void MoveByCharacterStepsOverEmojiAsOne()
    {
        // "a👍🏽b" is 6 units; one step right from 0 lands on 1, the next past the emoji at 5.
        TextEditor editor = Editor("a\U0001F44D\U0001F3FDb");
        editor.MoveTo(0, false);
        editor.MoveBy(1, false, false);
        Assert.That(editor.Caret, Is.EqualTo(1));
        editor.MoveBy(1, false, false);
        Assert.That(editor.Caret, Is.EqualTo(5));
        editor.MoveBy(-1, false, false);
        Assert.That(editor.Caret, Is.EqualTo(1));
        AssertValid(editor);
    }

    /// <summary>Move by word steps skip words and spaces.</summary>
    [Test]
    public void MoveByWordStepsSkipWordsAndSpaces()
    {
        TextEditor editor = Editor("hello world again");
        editor.MoveTo(0, false);
        editor.MoveBy(1, true, false);
        Assert.That(editor.Caret, Is.EqualTo(6));
        editor.MoveBy(1, true, false);
        Assert.That(editor.Caret, Is.EqualTo(12));
        editor.MoveBy(-1, true, false);
        Assert.That(editor.Caret, Is.EqualTo(6));
        editor.MoveBy(-1, true, false);
        Assert.That(editor.Caret, Is.EqualTo(0));
    }

    /// <summary>Move by at both ends stays put.</summary>
    [Test]
    public void MoveByAtBothEndsStaysPut()
    {
        TextEditor editor = Editor("ab");
        editor.MoveTo(0, false);
        editor.MoveBy(-1, false, false);
        Assert.That(editor.Caret, Is.EqualTo(0));
        editor.MoveBy(-1, true, false);
        Assert.That(editor.Caret, Is.EqualTo(0));
        editor.MoveTo(2, false);
        editor.MoveBy(1, false, false);
        Assert.That(editor.Caret, Is.EqualTo(2));
        editor.MoveBy(1, true, false);
        Assert.That(editor.Caret, Is.EqualTo(2));
    }

    /// <summary>Move by collapse rule without select.</summary>
    [Test]
    public void MoveByCollapseRuleWithoutSelect()
    {
        TextEditor left = Editor("abcd");
        left.MoveTo(1, false);
        left.MoveTo(3, true);
        left.MoveBy(-1, false, false);
        Assert.That(left.Caret, Is.EqualTo(1));
        Assert.That(left.Anchor, Is.EqualTo(1));
        Assert.That(left.HasSelection, Is.False);

        TextEditor right = Editor("abcd");
        right.MoveTo(3, false);
        right.MoveTo(1, true);
        right.MoveBy(1, false, false);
        Assert.That(right.Caret, Is.EqualTo(3));
        Assert.That(right.Anchor, Is.EqualTo(3));
        Assert.That(right.HasSelection, Is.False);
    }

    /// <summary>Move by with select extends selection.</summary>
    [Test]
    public void MoveByWithSelectExtendsSelection()
    {
        TextEditor editor = Editor("abcd");
        editor.MoveTo(1, false);
        editor.MoveBy(1, false, true);
        Assert.That(editor.Anchor, Is.EqualTo(1));
        Assert.That(editor.Caret, Is.EqualTo(2));
        Assert.That(editor.SelectedText, Is.EqualTo("b"));
        editor.MoveBy(1, true, true);
        Assert.That(editor.Caret, Is.EqualTo(4));
        Assert.That(editor.SelectedText, Is.EqualTo("bcd"));
    }

    /// <summary>Properties text assign goes through set text semantics.</summary>
    [Test]
    public void PropertiesTextAssignGoesThroughSetTextSemantics()
    {
        TextEditor editor = Editor("xy");
        Assert.That(editor.Text, Is.EqualTo("xy"));
        Assert.That(editor.Caret, Is.EqualTo(2));
        editor.MoveTo(0, false);
        editor.SetText("xy");
        Assert.That(editor.Caret, Is.EqualTo(0));
        editor.SetText("xyz");
        Assert.That(editor.Caret, Is.EqualTo(3));
    }

    // ---- Chaos and load ----

    [Test]
    public void SeededFuzzRandomOperationsKeepInvariants()
    {
        var random = new SeededRandom(20261223);
        string[] samples =
        [
            "hello world",
            "a\U0001F44D\U0001F3FDb e\u0301 \U0001F600++x_9",
            "",
            "   ",
            "one\ttwo  THREE",
        ];
        var editor = Editor("", 40);
        editor.SetText(samples[0]);
        for (int i = 0; i < 5000; i++)
        {
            switch (random.Next(10))
            {
                case 0: editor.SetText(samples[random.Next(samples.Length)]); break;
                case 1: editor.Insert(samples[random.Next(samples.Length)]); break;
                case 2: editor.DeleteBackward(random.Next(2) == 0); break;
                case 3: editor.DeleteForward(random.Next(2) == 0); break;
                case 4: editor.MoveTo(random.Next(-3, editor.Text.Length + 4), random.Next(2) == 0); break;
                case 5: editor.MoveBy(random.Next(2) == 0 ? -1 : 1, random.Next(2) == 0, random.Next(2) == 0); break;
                case 6: editor.SelectAll(); break;
                case 7: editor.SelectWord(random.Next(-2, editor.Text.Length + 3)); break;
                case 8: editor.Insert("z\U0001F600\n9"); break;
                case 9: editor.SetText(null); break;
            }
            AssertValid(editor, "operation " + i);
            Assert.That(editor.Start, Is.LessThanOrEqualTo(editor.End), "operation " + i);
            Assert.That(editor.HasSelection, Is.EqualTo(editor.Caret != editor.Anchor), "operation " + i);
            if (editor.HasSelection)
                Assert.That(editor.SelectedText.Length, Is.EqualTo(editor.End - editor.Start), "operation " + i);
        }
    }

    /// <summary>Seeded fuzz: filtered Editor Keeps Invariants And Filter - never throws and stays bounded.</summary>
    [Test]
    public void SeededFuzzFilteredEditorKeepsInvariantsAndFilter()
    {
        var random = new SeededRandom(987654321);
        var editor = Editor("", 25, char.IsLetterOrDigit);
        editor.SetText("ab12");
        for (int i = 0; i < 2000; i++)
        {
            switch (random.Next(6))
            {
                case 0: editor.Insert("x9\U0001F600 y_3"); break;
                case 1: editor.DeleteBackward(random.Next(2) == 0); break;
                case 2: editor.DeleteForward(random.Next(2) == 0); break;
                case 3: editor.MoveBy(random.Next(2) == 0 ? -1 : 1, random.Next(2) == 0, random.Next(2) == 0); break;
                case 4: editor.MoveTo(random.Next(-2, editor.Text.Length + 3), random.Next(2) == 0); break;
                case 5: editor.SelectAll(); break;
            }
            AssertValid(editor, "operation " + i);
            Assert.That(editor.Text.Length, Is.LessThanOrEqualTo(25), "operation " + i);
            foreach (char c in editor.Text)
                Assert.That(char.IsLetterOrDigit(c) || c == '_', Is.True, "operation " + i + " char " + (int)c);
        }
    }

}
