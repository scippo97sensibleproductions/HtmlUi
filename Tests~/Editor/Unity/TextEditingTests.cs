using System;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Tests.Engine;
using HtmlUi.Unity;
using NUnit.Framework;

namespace HtmlUi.Tests.Unity;

/// <summary>Typing, shortcuts and the clipboard in a text field, without a real keyboard.</summary>
internal sealed class TextEditingTests : IDisposable
{
    private sealed class FakeKeyboard : IHtmlUiKeyboard
    {
        /// <summary>Next.</summary>
        public KeyboardFrame Next { get; set; }
        /// <summary>Is Started.</summary>
        public bool IsStarted { get; private set; }
        public void Start() => IsStarted = true;
        public void Halt() => IsStarted = false;
        /// <summary>Reads bytes from a buffer.</summary>
        public KeyboardFrame Read()
        {
            var frame = Next;
            Next = default;
            return frame;
        }
    }

    private sealed class FakeClipboard : IHtmlUiClipboard
    {
        /// <summary>Text.</summary>
        public string Text { get; set; } = "";
    }

    /// <summary>Fake keyboard feeding frames.</summary>
    private readonly FakeKeyboard keyboard = new();
    /// <summary>Fake clipboard recording pastes.</summary>
    private readonly FakeClipboard clipboard = new();
    private UiPage page;
    private Element field;
    private TextEditing editing;

    /// <summary>Stops listening to the keyboard.</summary>
    public void Dispose() => editing?.Dispose();

    [SetUp] public void SetUp()
    {
        page = UiPage.Load("t.html", new MemoryLoader().Add("t.html", "<!doctype html><title>t</title><input id=\"f\"><button id=\"b\">B</button>"), new NoImages());
        page.SetViewport(400, 300);
        page.Update(0);
        field = page.Document.QuerySelector("#f");
        editing = new TextEditing(page, keyboard, clipboard);
        page.Focus(field);
    }

    /// <summary>Press.</summary>
    private bool Press(KeyboardFrame frame)
    {
        keyboard.Next = frame;
        return editing.Poll(1);
    }

    [Test] public void TypedTextAndCaretKeysReachTheField()
    {
        Assert.IsTrue(Press(new KeyboardFrame("abc", null, false, false, EditCommand.None, true)));
        Press(new KeyboardFrame("", EditKey.Backspace, false, false, EditCommand.None, true));
        Assert.AreEqual("ab", field.GetAttribute("value"));
    }

    [Test] public void CutAndPasteUseTheClipboard()
    {
        Press(new KeyboardFrame("abc", null, false, false, EditCommand.None, true));
        Press(new KeyboardFrame("", null, false, true, EditCommand.SelectAll, true));
        Press(new KeyboardFrame("", null, false, true, EditCommand.Cut, true));
        Assert.AreEqual("abc", clipboard.Text);
        Assert.AreEqual("", field.GetAttribute("value") ?? "");
        Press(new KeyboardFrame("", null, false, true, EditCommand.Copy, true));
        Assert.AreEqual("abc", clipboard.Text, "copying nothing keeps the clipboard");
        Press(new KeyboardFrame("", null, false, true, EditCommand.Paste, true));
        Assert.AreEqual("abc", field.GetAttribute("value"));
    }

    [Test] public void ListensOnlyWhileAFieldIsEdited()
    {
        editing.Poll(1);
        Assert.IsTrue(keyboard.IsStarted);
        page.Focus(page.Document.QuerySelector("#b"));
        Assert.IsFalse(Press(new KeyboardFrame("x", null, false, false, EditCommand.None, true)));
        Assert.IsFalse(keyboard.IsStarted);
    }
}
