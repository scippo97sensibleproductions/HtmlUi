using System;
using System.Collections.Generic;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;
using HtmlUi.Paint;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>Contract tests for today's additions: validation, details, meter, textarea, scroll API, animation events.</summary>
[TestFixture]
internal sealed class TodayFeaturesTests
{
    private static readonly string[] OpacityOnce = ["opacity"];
    private static readonly string[] FadeOnce = ["fade"];
    private static readonly int[] ButtonOne = [1];
    private static UiPage Open(string body, string css = "")
    {
        var loader = new MemoryLoader().Add("t.html",
            $"<!doctype html><html><head><title>t</title><style>body{{margin:0}}{css}</style></head><body>{body}</body></html>");
        var page = UiPage.Load("t.html", loader, new NoImages());
        page.SetViewport(800, 600);
        page.Update(0);
        return page;
    }

    private static Element El(UiPage page, string id) => page.Document.GetElementById(id);

    // ---- Form validation (IsValid + pseudo-classes) ----

    [TestCase("", "required", false)]
    [TestCase("x", "required", true)]
    [TestCase("", "", true)]
    [TestCase("ab", "minlength=2", true)]
    [TestCase("a", "minlength=2", false)]
    [TestCase("abc", "maxlength=2", false)]
    [TestCase("ab", "maxlength=2", true)]
    [TestCase("123", "pattern=[0-9]+", true)]
    [TestCase("12a", "pattern=[0-9]+", false, "pattern anchors the whole value")]
    [TestCase("a12", "pattern=[0-9]+", false)]
    [TestCase("", "pattern=[0-9]+", true, "empty passes pattern")]
    public void TextValidation(string value, string attributes, bool expected, string note = "")
    {
        var page = Open($"<input id=f value='{value}' {attributes}>");
        Assert.That(FormControls.IsValid(El(page, "f")), Is.EqualTo(expected), note);
    }

    [Test]
    public void NumberValidationBoundaries()
    {
        var page = Open("<input id=a type=number value=5 min=5 max=10><input id=b type=number value=4 min=5>"
            + "<input id=c type=number value=11 max=10><input id=d type=number value=abc>");
        Assert.That(FormControls.IsValid(El(page, "a")), Is.True, "at min boundary");
        Assert.That(FormControls.IsValid(El(page, "b")), Is.False, "below min");
        Assert.That(FormControls.IsValid(El(page, "c")), Is.False, "above max");
        Assert.That(FormControls.IsValid(El(page, "d")), Is.False, "not a number");
    }

    [Test]
    public void CheckboxAndRadioRequired()
    {
        var page = Open("<input id=c type=checkbox required><input id=r1 type=radio name=g required>"
            + "<input id=r2 type=radio name=g>");
        Assert.That(FormControls.IsValid(El(page, "c")), Is.False);
        Assert.That(FormControls.IsValid(El(page, "r1")), Is.False);
        Assert.That(FormControls.IsValid(El(page, "r2")), Is.True, "not required itself");
        El(page, "c").SetAttribute("checked", "");
        El(page, "r2").SetAttribute("checked", "");
        page.Update(0.1);
        Assert.That(FormControls.IsValid(El(page, "c")), Is.True);
        Assert.That(FormControls.IsValid(El(page, "r1")), Is.True, "group has a checked radio");
    }

    [Test]
    public void ValidInvalidRequiredPseudoClassesMatch()
    {
        var page = Open("<input id=bad required value=''><input id=good required value='x'><input id=free value=''>",
            "#bad:invalid { color: rgb(255,0,0) } #good:valid { color: rgb(0,255,0) }");
        Assert.That(ElementStyles.Find(El(page, "bad"))?.Main?.Color, Is.EqualTo(new Color4(1f, 0f, 0f, 1f)));
        Assert.That(ElementStyles.Find(El(page, "good"))?.Main?.Color, Is.EqualTo(new Color4(0f, 1f, 0f, 1f)));
        Assert.That(page.Document.QuerySelector("#bad:invalid"), Is.SameAs(El(page, "bad")));
        Assert.That(page.Document.QuerySelector("#good:required"), Is.SameAs(El(page, "good")));
        Assert.That(page.Document.QuerySelector("#free:optional"), Is.SameAs(El(page, "free")));
    }

    // ---- details/summary ----

    [Test]
    public void DetailsTogglesOnSummaryClickAndFiresToggle()
    {
        var page = Open("<details id=d><summary id=s>More</summary><p id=body>Hidden text</p></details>");
        var toggles = 0;
        El(page, "d").AddEventListener("toggle", _ => toggles++);
        var summary = El(page, "s").GetBox();
        Assert.That(summary, Is.Not.Null);
        page.PointerMove(summary.X + 2f, summary.Y + 2f);
        page.PointerDown(0);
        page.PointerUp(0);
        page.Update(0.1);
        Assert.That(El(page, "d").HasAttribute("open"), Is.True);
        Assert.That(toggles, Is.EqualTo(1));
        page.PointerMove(summary.X + 2f, summary.Y + 2f);
        page.PointerDown(0);
        page.PointerUp(0);
        page.Update(0.2);
        Assert.That(El(page, "d").HasAttribute("open"), Is.False);
        Assert.That(toggles, Is.EqualTo(2));
    }

    [Test]
    public void ClosedDetailsHideTheirContent()
    {
        var page = Open("<details id=d><summary>More</summary><p id=body>Hidden</p></details><details id=o open><summary>More</summary><p id=shown>Shown</p></details>");
        Assert.That(ElementStyles.Find(El(page, "body"))?.Main?.Display, Is.EqualTo(Display.None));
        Assert.That(ElementStyles.Find(El(page, "shown"))?.Main?.Display, Is.Not.EqualTo(Display.None));
    }

    // ---- meter ----

    [Test]
    public void MeterFractionAndValue()
    {
        var page = Open("<meter id=m value=0.7></meter><meter id=n value=5 min=0 max=10></meter>");
        Assert.That(RangeValue.Of(El(page, "m")).Fraction, Is.EqualTo(0.7).Within(1e-9));
        Assert.That(RangeValue.Of(El(page, "n")).Fraction, Is.EqualTo(0.5).Within(1e-9));
        Assert.That(El(page, "m").GetBox(), Is.Not.Null);
    }

    // ---- textarea ----

    [Test]
    public void TextareaHoldsMultilineTextAndEdits()
    {
        var page = Open("<textarea id=t rows=3>line one\nline two</textarea>");
        var area = El(page, "t");
        Assert.That(FormControls.TextAreaValue(area), Is.EqualTo("line one\nline two"));
        Assert.That(page.Focus(area), Is.True);
        Assert.That(page.EditedField, Is.SameAs(area));
        page.PressEditKey(EditKey.End);
        page.TypeText("\nthird");
        Assert.That(FormControls.TextAreaValue(area), Does.Contain("third"), "typed text landed in the value");
        Assert.That(area.TextContent, Does.Contain("third"), "typed text also landed in the content");
    }

    [Test]
    public void TextareaPlaceholderShowsWhenEmpty()
    {
        var page = Open("<textarea id=t placeholder='Write here'></textarea>");
        Assert.That(FormControls.ShowsPlaceholder(El(page, "t")), Is.True);
        Assert.That(El(page, "t").GetBox(), Is.Not.Null);
    }

    // ---- Scroll API ----

    [Test]
    public void ScrollToClampsAndScrollIntoViewWorks()
    {
        var page = Open("<div id=sc style='width:100px;height:100px;overflow:auto'><div style='width:300px;height:300px'></div></div>");
        var scroller = El(page, "sc");
        var box = scroller.GetBox();
        Assert.That(box, Is.Not.Null);
        Assert.That(page.ScrollTo(scroller, 50f, 60f), Is.True);
        Assert.That(box.ScrollX, Is.EqualTo(50f));
        Assert.That(box.ScrollY, Is.EqualTo(60f));
        Assert.That(page.ScrollTo(scroller, 99999f, -5f), Is.True, "clamped to range");
        Assert.That(box.ScrollX, Is.LessThanOrEqualTo(300f));
        Assert.That(box.ScrollY, Is.EqualTo(0f));
        Assert.That(page.ScrollTo(scroller, box.ScrollX, box.ScrollY), Is.False, "already there");
        Assert.That(page.ScrollTo(null, 0f, 0f), Is.False);
        Assert.That(page.ScrollIntoView(null), Is.False);
    }

    // ---- Animation lifecycle events ----

    [Test]
    public void TransitionEndFiresExactlyOnce()
    {
        var page = new Css.Animation.AnimatedPage(
            "#x { opacity: 1; transition: opacity 0.2s linear } #x.on { opacity: 0 }",
            "<div id=x></div>");
        var ends = new List<string>();
        page["x"].AddEventListener("transitionend", e => ends.Add(e.PropertyName ?? ""));
        page["x"].ClassList.Add("on");
        page.At(10);
        page.At(10.1);
        Assert.That(ends, Is.Empty, "not finished yet");
        page.At(10.3);
        Assert.That(ends, Is.EqualTo(OpacityOnce), "exactly one transitionend, for opacity");
        page.At(11);
        page.At(12);
        Assert.That(ends.Count, Is.EqualTo(1), "no repeat after finishing");
    }

    [Test]
    public void AnimationEndFiresOnceWithName()
    {
        var page = Open("<div id=a></div>",
            "@keyframes fade { from { opacity: 0 } to { opacity: 1 } } #a { animation: fade 0.2s }");
        var ends = new List<string>();
        El(page, "a").AddEventListener("animationend", e => ends.Add(e.AnimationName ?? ""));
        for (int i = 1; i <= 10; i++) page.Update(i * 0.05);
        Assert.That(ends, Is.EqualTo(FadeOnce));
    }

    // ---- Double-click word selection ----

    [Test]
    public void DoubleClickSelectsWordWithinWindow()
    {
        var page = Open("<input id=f value='hello world'>");
        var field = El(page, "f");
        page.Focus(field);
        var box = field.GetBox();
        Assert.That(box, Is.Not.Null);
        float x = box.X + box.Border.Left + box.Padding.Left + 55f; // inside "world"
        float y = box.Y + box.Border.Top + box.Padding.Top + 4f;
        page.PointerMove(x, y);
        page.PointerDown(0);
        page.PointerUp(0);
        page.Update(0.1);
        page.PointerMove(x + 1f, y);
        page.PointerDown(0);
        page.PointerUp(0);
        page.Update(0.2);
        Assert.That(page.SelectedText, Is.EqualTo("world"));
    }

    [Test]
    public void SlowSecondClickDoesNotSelectWord()
    {
        var page = Open("<input id=f value='hello world'>");
        var field = El(page, "f");
        page.Focus(field);
        var box = field.GetBox();
        Assert.That(box, Is.Not.Null);
        float x = box.X + box.Border.Left + box.Padding.Left + 55f;
        float y = box.Y + box.Border.Top + box.Padding.Top + 4f;
        page.PointerMove(x, y);
        page.PointerDown(0);
        page.PointerUp(0);
        page.Update(0.1);
        page.Update(2.0);
        page.PointerMove(x, y);
        page.PointerDown(0);
        page.PointerUp(0);
        Assert.That(page.SelectedText, Is.Not.EqualTo("world"));
        Assert.That(page.SelectedText, Is.EqualTo(""), "a slow second click just places the caret, no word selection");
    }

    [Test]
    public void ContextMenuFiresOnSecondaryButton()
    {
        var page = Open("<div id=t>slot</div>");
        var seen = new List<int>();
        El(page, "t").AddEventListener("contextmenu", e => seen.Add(e.Button));
        page.PointerMove(5, 5);
        page.PointerDown(1);
        page.PointerUp(1);
        Assert.That(seen, Is.EqualTo(ButtonOne));
    }

    // ---- InheritedVersion cache contract ----

    [Test]
    public void PaintOnlyParentChangeKeepsChildStyleInstance()
    {
        var page = Open("<div id=p><span id=c>text</span></div>", "#p { color: #111 }");
        var childBefore = ElementStyles.Find(El(page, "c"))?.Main;
        El(page, "p").SetAttribute("style", "color: #111; background-color: #222");
        page.Update(0.1);
        var childAfter = ElementStyles.Find(El(page, "c"))?.Main;
        Assert.That(childAfter, Is.SameAs(childBefore), "background-only change must not restyle the child");
        El(page, "p").SetAttribute("style", "color: #333");
        page.Update(0.2);
        Assert.That(ElementStyles.Find(El(page, "c"))?.Main?.Color, Is.EqualTo(new Color4(0.2f, 0.2f, 0.2f, 1f)), "inherited change restyles");
    }
}
