using System.Collections.Generic;
using System.Linq;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Paint;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>Form controls on whole pages, used the way a player uses them.</summary>
internal sealed class FormControlTests
{
    private static readonly string[] ExpectedDraggingASliderFollowsTheMiddleOfTheThumb = new[] { "input r", "input r", "input r", "change r" };
    private static readonly string[] ExpectedADialogThatOpensOrARemovedSliderEndsTheDrag = new[] { "input r" };
    private static readonly string[] ExpectedLeftAndRightMoveAFocusedSlider = new[] { "input r", "change r" };
    private static readonly string[] ExpectedTypingReplacesTheSelectionOfAFieldThatGotTheFocus = new[] { "input t", "input t", "input t" };
    private static readonly string[] ExpectedChangeIsSentOnceWhenTheFieldIsLeft = new[] { "input t", "change t" };
    private static readonly string[] ExpectedNumberCommitClampsOnce = new[] { "input t", "input t", "change t" };
    private static readonly string[] ExpectedOneRadioButtonPerNameIsChecked = new[] { "input b", "change b" };
    private const string Css = "body { margin: 0 } input { position: absolute; left: 0; box-sizing: border-box; margin: 0; border: 0; padding: 0 }"
        + " [type=range] { top: 0; width: 216px; height: 20px } .text { top: 100px; width: 100px; height: 30px; font-size: 20px }"
        + " [type=checkbox], [type=radio] { top: 200px; width: 20px; height: 20px } label { position: absolute; left: 0; top: 300px; width: 200px; height: 40px }";

    private readonly List<string> heard = [];

    /// <summary>Open.</summary>
    private UiPage Open(string body)
    {
        heard.Clear();
        var loader = new MemoryLoader().Add("t.html", $"<!doctype html><html><head><title>t</title><meta name=viewport content='width=1000,height=600'><style>{Css}</style></head><body>{body}</body></html>");
        var page = UiPage.Load("t.html", loader, new NoImages());
        foreach (string type in new[] { "input", "change" }) page.Document.Body.AddEventListener(type, e => heard.Add($"{type} {e.Target.Id}"));
        page.SetViewport(1000, 600);
        page.Update(0);
        return page;
    }

    /// <summary>Reads the element by id.</summary>
    private static Element Get(UiPage page, string id) => page.Document.GetElementById(id);

    /// <summary>Value.</summary>
    private static string Value(UiPage page, string id) => Get(page, id).GetAttribute("value");

    /// <summary>Click.</summary>
    private static void Click(UiPage page, float x, float y)
    {
        page.PointerMove(x, y);
        page.PointerDown(0);
        page.PointerUp(0);
        page.Update(0);
    }

    [Test] public void DraggingASliderFollowsTheMiddleOfTheThumb()
    {
        var page = Open("<input id=r type=range value=0>");
        page.PointerMove(108, 10);
        page.PointerDown(0);
        Assert.AreEqual("50", Value(page, "r"));
        page.PointerMove(158, 400);
        page.Update(0);
        Assert.AreEqual("75", Value(page, "r"), "Leaving the slider upwards or downwards keeps it held.");
        page.PointerMove(5000, 10);
        page.PointerUp(0);
        Assert.AreEqual("100", Value(page, "r"));
        page.PointerMove(8, 10);
        Assert.AreEqual("100", Value(page, "r"), "It is released.");
        Assert.AreEqual(ExpectedDraggingASliderFollowsTheMiddleOfTheThumb, heard);
    }

    /// <summary>A dialog that opens or a removed slider ends the drag.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public void ADialogThatOpensOrARemovedSliderEndsTheDrag(bool opensDialog)
    {
        var page = Open("<input id=r type=range value=0><dialog id=d><button>B</button></dialog>");
        var slider = Get(page, "r");
        page.PointerMove(108, 10);
        page.PointerDown(0);
        if (opensDialog) Get(page, "d").SetAttribute("open", "");
        else slider.Remove();
        page.Update(0);
        page.PointerMove(158, 10);
        page.PointerUp(0);
        Assert.AreEqual("50", slider.GetAttribute("value"));
        Assert.AreEqual(ExpectedADialogThatOpensOrARemovedSliderEndsTheDrag, heard);
    }

    [Test] public void AnOpenDialogInsideAClosedOneBlocksNothing()
    {
        var page = Open("<button id=a autofocus>A</button><dialog id=outer open><button id=x>X</button><dialog id=inner><button id=y>Y</button></dialog></dialog>");
        Get(page, "inner").SetAttribute("open", "");
        page.Update(0);
        Assert.AreEqual("y", page.FocusedElement.Id);
        Get(page, "outer").RemoveAttribute("open");
        page.Update(0);
        Assert.IsNull(page.ModalRoot);
        Assert.IsTrue(page.Focus(Get(page, "a")));
    }

    [Test] public void LeftAndRightMoveAFocusedSlider()
    {
        var page = Open("<input id=r type=range min=0 max=1 step=0.1 value=0.3 autofocus><button id=b style='position:absolute;left:500px;top:0'>B</button>");
        page.Focus(Get(page, "r"));
        page.Navigate(NavDirection.Right);
        Assert.AreEqual("0.4", Value(page, "r"));
        Assert.AreEqual("r", page.FocusedElement.Id);
        Assert.AreEqual(ExpectedLeftAndRightMoveAFocusedSlider, heard);
    }

    [Test] public void SliderPositionReachesTheStyles()
    {
        var page = Open("<input id=r type=range value=25>");
        float Thumb() => Get(page, "r").GetBox().Children.Single(c => c.Kind == BoxKind.After).X;
        Assert.AreEqual(50f, Thumb(), 0.01f);
        Get(page, "r").SetAttribute("value", "50");
        page.Update(0);
        Assert.AreEqual(100f, Thumb(), 0.01f);
    }

    [Test] public void DisabledSliderStaysWhereItIs()
    {
        var page = Open("<input id=r type=range value=0 disabled>");
        Click(page, 108, 10);
        Assert.AreEqual("0", Value(page, "r"));
    }

    [Test] public void TypingReplacesTheSelectionOfAFieldThatGotTheFocus()
    {
        var page = Open("<input id=t class=text value=old>");
        Assert.IsNull(page.EditedField);
        page.Focus(Get(page, "t"));
        Assert.AreEqual("t", page.EditedField.Id);
        Assert.AreEqual("old", page.SelectedText);
        page.TypeText("n");
        page.TypeText("ew");
        Assert.AreEqual("new", Value(page, "t"));
        page.PressEditKey(EditKey.Backspace);
        Assert.AreEqual("ne", Value(page, "t"));
        Assert.AreEqual(ExpectedTypingReplacesTheSelectionOfAFieldThatGotTheFocus, heard);
    }

    [Test] public void ChangeIsSentOnceWhenTheFieldIsLeft()
    {
        var page = Open("<input id=t class=text>");
        page.Focus(Get(page, "t"));
        page.TypeText("a");
        page.Blur();
        Assert.AreEqual(ExpectedChangeIsSentOnceWhenTheFieldIsLeft, heard);
        Assert.IsNull(Get(page, "t").GetSelection());
        page.Focus(Get(page, "t"));
        page.Blur();
        Assert.AreEqual(2, heard.Count, "Nothing changed the second time.");
    }

    [Test] public void SubmitSendsChangeAndKeepsEditing()
    {
        var page = Open("<input id=t class=text>");
        page.Focus(Get(page, "t"));
        page.TypeText("a");
        page.Submit();
        page.Blur();
        Assert.AreEqual(ExpectedChangeIsSentOnceWhenTheFieldIsLeft, heard);
    }

    [Test] public void AChangeHandlerWritingBackDoesNotLoop()
    {
        // The pose-panel pattern: on change, rewrite the field from the (formatted) model value.
        var page = Open("<input id=t class=text type=number>");
        var field = Get(page, "t");
        field.AddEventListener("change", _ => field.SetAttribute("value", "5"));
        page.Focus(field);
        page.TypeText("5");
        Assert.IsTrue(page.Submit());
        page.Update(0);
        Assert.AreEqual(ExpectedChangeIsSentOnceWhenTheFieldIsLeft, heard);
        Assert.AreEqual(0, page.Diagnostics.Items.Count(d => d.Code == "HTML010"));
    }

    [Test] public void RepeatedExternalRewritesWhileEditingAreHeldAndReported()
    {
        var page = Open("<input id=t class=text value=old>");
        var field = Get(page, "t");
        page.Focus(field);
        field.SetAttribute("value", "new1");
        page.Update(0);
        Assert.AreEqual("new1", field.GetAttribute("value"));
        field.SetAttribute("value", "new2");
        page.Update(0);
        field.SetAttribute("value", "new3");
        page.Update(0);
        Assert.AreEqual(1, page.Diagnostics.Items.Count(d => d.Code == "HTML010"));
        page.Blur();
        Assert.AreEqual("new3", field.GetAttribute("value"));
    }

    [Test] public void NumberCommitClampsOnce()
    {
        var page = Open("<input id=t class=text type=number max=10>");
        page.Focus(Get(page, "t"));
        page.TypeText("99");
        page.Submit();
        Assert.AreEqual("10", Value(page, "t"));
        Assert.AreEqual(ExpectedNumberCommitClampsOnce, heard);
        page.Blur();
        Assert.AreEqual(3, heard.Count, "Nothing new to commit on blur.");
    }

    [Test] public void ClickPutsTheCaretBetweenTheNearestCharacters()
    {
        var page = Open("<input id=t class=text value=abcd>");
        var box = Get(page, "t").GetBox();
        Click(page, TextFieldMetrics.XOf(box, 2) + 1f, 115);
        page.TypeText("-");
        Assert.AreEqual("ab-cd", Value(page, "t"));
    }

    [Test] public void DraggingSelectsText()
    {
        var page = Open("<input id=t class=text value=abcd>");
        var box = Get(page, "t").GetBox();
        page.PointerMove(TextFieldMetrics.XOf(box, 1), 115);
        page.PointerDown(0);
        page.PointerMove(TextFieldMetrics.XOf(box, 3), 115);
        page.PointerUp(0);
        Assert.AreEqual("bc", page.SelectedText);
    }

    [Test] public void LongTextScrollsWithTheCaret()
    {
        var page = Open("<input id=t class=text value=0123456789012345678901234567890123456789>");
        page.Focus(Get(page, "t"));
        page.Update(0);
        LayoutBox Box() => Get(page, "t").GetBox();
        float caret = TextFieldMetrics.XOf(Box(), 40);
        Assert.That(caret - Box().ScrollX, Is.InRange(90f, 100f));
        page.PressEditKey(EditKey.Home);
        page.Update(0);
        Assert.AreEqual(0f, Box().ScrollX);
    }

    [Test] public void PasswordsAreHiddenAndCannotBeCopied()
    {
        var page = Open("<input id=t class=text type=password value=abc>");
        page.Focus(Get(page, "t"));
        Assert.AreEqual("", page.SelectedText);
        var text = Get(page, "t").GetBox().Children.Single(c => c.Kind == BoxKind.Text);
        Assert.AreEqual("\u2022\u2022\u2022", text.Text);
    }

    [Test] public void NumberFieldsAndMaxLengthRefuseTheRest()
    {
        var page = Open("<input id=t class=text type=number maxlength=3>");
        page.Focus(Get(page, "t"));
        page.TypeText("a1b2.55");
        Assert.AreEqual("12.", Value(page, "t"));
    }

    [Test] public void ReadOnlyFieldsAreNotEdited()
    {
        var page = Open("<input id=t class=text value=a readonly>");
        page.Focus(Get(page, "t"));
        page.TypeText("b");
        Assert.IsNull(page.EditedField);
        Assert.AreEqual("a", Value(page, "t"));
    }

    [Test] public void EnterInAFormClicksItsSubmitButton()
    {
        var page = Open("<form><input id=t class=text><button id=no type=button></button><div><button id=yes></button></div></form><input id=lone class=text style='top:300px'>");
        int yes = 0, no = 0;
        Get(page, "yes").OnClick(() => yes++);
        Get(page, "no").OnClick(() => no++);
        page.Focus(Get(page, "t"));
        page.TypeText("a");
        page.Submit();
        Assert.AreEqual((1, 0), (yes, no));
        CollectionAssert.Contains(heard, "change t", "the text is complete before the button acts");
        page.Focus(Get(page, "lone"));
        page.Submit();
        Assert.AreEqual((1, 0), (yes, no));
    }

    [Test] public void CheckboxTogglesByClickSubmitAndLabel()
    {
        var page = Open("<input id=c type=checkbox><label for=c>Invert</label>");
        Click(page, 10, 210);
        Assert.IsTrue(Get(page, "c").HasAttribute("checked"));
        page.Submit();
        Assert.IsFalse(Get(page, "c").HasAttribute("checked"));
        Click(page, 150, 320);
        Assert.IsTrue(Get(page, "c").HasAttribute("checked"));
        Assert.AreEqual("c", page.FocusedElement.Id);
        Assert.AreEqual(6, heard.Count);
    }

    [Test] public void OneRadioButtonPerNameIsChecked()
    {
        var page = Open("<input id=a type=radio name=n checked><input id=b type=radio name=n style='left:100px'><input id=o type=radio name=other checked style='left:200px'>");
        Click(page, 110, 210);
        Assert.IsFalse(Get(page, "a").HasAttribute("checked"));
        Assert.IsTrue(Get(page, "b").HasAttribute("checked"));
        Assert.IsTrue(Get(page, "o").HasAttribute("checked"));
        Click(page, 110, 210);
        Assert.AreEqual(ExpectedOneRadioButtonPerNameIsChecked, heard);
    }

    [Test] public void ScrollbarThumbCanBeDragged()
    {
        var page = Open("<div id=s style='position:absolute;left:300px;top:0;width:200px;height:100px;overflow-y:auto'><div style='height:400px'></div></div>");
        page.PointerMove(497, 5);
        page.PointerDown(0);
        page.PointerMove(497, 42.5f);
        Assert.AreEqual(150f, Get(page, "s").GetBox().ScrollY, 0.01f);
        page.PointerUp(0);
        page.PointerMove(497, 5);
        Assert.AreEqual(150f, Get(page, "s").GetBox().ScrollY, 0.01f);
    }
}
