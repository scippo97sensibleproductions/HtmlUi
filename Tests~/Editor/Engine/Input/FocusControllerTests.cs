using System;
using System.Collections.Generic;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>Who holds focus, the events around each move, and how an open dialog keeps it.</summary>
[TestFixture]
public sealed class FocusControllerTests
{
    private sealed class Rig
    {
        public Document Doc;
        public FocusController Controller;
        public List<Element> Changes = [];
        public List<string> Events = [];

        /// <summary>By id.</summary>
        public Element ById(string id) => Doc.GetElementById(id);
    }

    /// <summary>Shown.</summary>
    private static void Shown(Element element)
    {
        for (Element current = element; current != null; current = current.ParentElement)
            TestStyles.Set(current, new ComputedStyle(), isRendered: true);
    }

    /// <summary>Shown all.</summary>
    private static void ShownAll(Document doc)
    {
        foreach (Element element in doc.AllElements()) Shown(element);
    }

    /// <summary>Build.</summary>
    private static Rig Build(string html)
    {
        Document doc = HtmlParser.Parse(html, "t.html", new DiagnosticBag());
        ShownAll(doc);
        var rig = new Rig { Doc = doc, Controller = new FocusController(doc) };
        rig.Controller.Changed += element => rig.Changes.Add(element);
        return rig;
    }

    /// <summary>Log.</summary>
    private static void Log(Rig rig, params string[] ids)
    {
        foreach (string id in ids)
        {
            Element element = rig.ById(id);
            element?.AddEventListener("focus", _ => rig.Events.Add("focus:" + id));
            element?.AddEventListener("blur", _ => rig.Events.Add("blur:" + id));
        }
    }

    /// <summary>Focused count.</summary>
    private static int FocusedCount(Document doc)
    {
        int count = 0;
        foreach (Element element in doc.AllElements())
            if ((element.State & ElementState.Focus) != 0) count++;
        return count;
    }

    /// <summary>Focus sets state and fires focus then changed.</summary>
    [Test]
    public void Focus_SetsStateAndFiresFocusThenChanged()
    {
        Rig rig = Build("<html><body><button id=a>1</button><button id=b>2</button></body></html>");
        Log(rig, "a", "b");
        Assert.That(rig.Controller.Focus(rig.ById("a"), true), Is.True);
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("a")));
        Assert.That(rig.ById("a").State & ElementState.Focus, Is.Not.EqualTo(0));
        Assert.That(rig.ById("a").State & ElementState.FocusVisible, Is.Not.EqualTo(0));
        Assert.That(rig.Events, Is.EqualTo(new[] { "focus:a" }));
        Assert.That(rig.Changes, Is.EqualTo(new Element[] { rig.ById("a") }));
    }

    /// <summary>Focus without visible omits focus visible.</summary>
    [Test]
    public void Focus_WithoutVisible_OmitsFocusVisible()
    {
        Rig rig = Build("<html><body><button id=a>1</button></body></html>");
        Assert.That(rig.Controller.Focus(rig.ById("a"), false), Is.True);
        Assert.That(rig.ById("a").State & ElementState.Focus, Is.Not.EqualTo(0));
        Assert.That(rig.ById("a").State & ElementState.FocusVisible, Is.EqualTo(ElementState.None));
    }

    /// <summary>Focus same element again only updates visible.</summary>
    [Test]
    public void Focus_SameElementAgain_OnlyUpdatesVisible()
    {
        Rig rig = Build("<html><body><button id=a>1</button></body></html>");
        Log(rig, "a");
        rig.Controller.Focus(rig.ById("a"), false);
        rig.Events.Clear();
        rig.Changes.Clear();
        Assert.That(rig.Controller.Focus(rig.ById("a"), true), Is.True);
        Assert.That(rig.ById("a").State & ElementState.FocusVisible, Is.Not.EqualTo(0));
        Assert.That(rig.Events, Is.Empty);
        Assert.That(rig.Changes, Is.Empty);
        Assert.That(rig.Controller.Focus(rig.ById("a"), true), Is.False);
    }

    /// <summary>Focus null or unfocusable has no effect.</summary>
    [Test]
    public void Focus_NullOrUnfocusable_HasNoEffect()
    {
        Rig rig = Build("<html><body><div id=d>x</div><button id=a>1</button></body></html>");
        Log(rig, "d", "a");
        Assert.That(rig.Controller.Focus(null, true), Is.False);
        Assert.That(rig.Controller.Focus(rig.ById("d"), true), Is.False);
        Assert.That(rig.Controller.Focused, Is.Null);
        Assert.That(rig.Events, Is.Empty);
        Assert.That(rig.Changes, Is.Empty);
    }

    /// <summary>Focus disabled button is refused.</summary>
    [Test]
    public void Focus_DisabledButton_IsRefused()
    {
        Rig rig = Build("<html><body><button id=a disabled>1</button></body></html>");
        Assert.That(rig.Controller.Focus(rig.ById("a"), true), Is.False);
        Assert.That(rig.Controller.Focused, Is.Null);
        Assert.That(FocusedCount(rig.Doc), Is.EqualTo(0));
    }

    /// <summary>Focus tabindex minus one is accepted from code.</summary>
    [Test]
    public void Focus_TabindexMinusOne_IsAcceptedFromCode()
    {
        Rig rig = Build("<html><body><div id=a tabindex=\"-1\">x</div></body></html>");
        Assert.That(rig.Controller.Focus(rig.ById("a"), true), Is.True);
    }

    /// <summary>Focus tabindex zero and positive are accepted.</summary>
    [Test]
    public void Focus_TabindexZeroAndPositive_AreAccepted()
    {
        Rig rig = Build("<html><body><div id=a tabindex=\"0\">x</div><div id=b tabindex=\"3\">y</div></body></html>");
        Assert.That(rig.Controller.Focus(rig.ById("a"), false), Is.True);
        Assert.That(rig.Controller.Focus(rig.ById("b"), false), Is.True);
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("b")));
    }

    /// <summary>Focus link needs href.</summary>
    [Test]
    public void Focus_LinkNeedsHref()
    {
        Rig rig = Build("<html><body><a id=a>x</a><a id=b href=\"#\">y</a></body></html>");
        Assert.That(rig.Controller.Focus(rig.ById("a"), true), Is.False);
        Assert.That(rig.Controller.Focus(rig.ById("b"), true), Is.True);
    }

    /// <summary>Focus hidden element is refused.</summary>
    [Test]
    public void Focus_HiddenElement_IsRefused()
    {
        Rig rig = Build("<html><body><button id=a>1</button></body></html>");
        TestStyles.Set(rig.ById("a"), new ComputedStyle { Display = Display.None }, isRendered: false);
        Assert.That(rig.Controller.Focus(rig.ById("a"), true), Is.False);
    }

    /// <summary>Focus hidden via visibility is refused.</summary>
    [Test]
    public void Focus_HiddenViaVisibility_IsRefused()
    {
        Rig rig = Build("<html><body><button id=a>1</button></body></html>");
        TestStyles.Set(rig.ById("a"), new ComputedStyle { Visibility = Visibility.Hidden }, isRendered: true);
        Assert.That(rig.Controller.Focus(rig.ById("a"), true), Is.False);
    }

    /// <summary>Focus not rendered is refused.</summary>
    [Test]
    public void Focus_NotRendered_IsRefused()
    {
        Rig rig = Build("<html><body><div id=w><button id=a>1</button></div></body></html>");
        TestStyles.Set(rig.ById("a"), new ComputedStyle { Display = Display.None }, isRendered: false);
        Assert.That(rig.Controller.Focus(rig.ById("a"), true), Is.False);
    }

    /// <summary>Focus moves state from old to new before events.</summary>
    [Test]
    public void Focus_MovesStateFromOldToNew_BeforeEvents()
    {
        Rig rig = Build("<html><body><button id=a>1</button><button id=b>2</button></body></html>");
        Element a = rig.ById("a"), b = rig.ById("b");
        bool blurSawNewState = false, focusSawOldCleared = false;
        a.AddEventListener("blur", _ => blurSawNewState = (b.State & ElementState.Focus) != 0);
        b.AddEventListener("focus", _ => focusSawOldCleared = (a.State & ElementState.Focus) == 0);
        Log(rig, "a", "b");
        rig.Controller.Focus(a, true);
        rig.Events.Clear();
        Assert.That(rig.Controller.Focus(b, true), Is.True);
        Assert.That(blurSawNewState, Is.True);
        Assert.That(focusSawOldCleared, Is.True);
        Assert.That(rig.Events, Is.EqualTo(new[] { "blur:a", "focus:b" }));
        Assert.That(rig.Changes[^1], Is.SameAs(b));
        Assert.That(FocusedCount(rig.Doc), Is.EqualTo(1));
    }

    /// <summary>Focus events do not bubble.</summary>
    [Test]
    public void Focus_EventsDoNotBubble()
    {
        Rig rig = Build("<html><body><button id=a>1</button></body></html>");
        bool bodySaw = false;
        rig.Doc.Body.AddEventListener("focus", _ => bodySaw = true);
        rig.Controller.Focus(rig.ById("a"), true);
        Assert.That(bodySaw, Is.False);
    }

    /// <summary>Focus handler in blur moving focus stops outer move.</summary>
    [Test]
    public void Focus_HandlerInBlur_MovingFocus_StopsOuterMove()
    {
        Rig rig = Build("<html><body><button id=a>1</button><button id=b>2</button><button id=c>3</button></body></html>");
        Element a = rig.ById("a"), b = rig.ById("b"), c = rig.ById("c");
        rig.Controller.Focus(a, true);
        rig.Changes.Clear();
        Log(rig, "a", "b", "c");
        a.AddEventListener("blur", _ => rig.Controller.Focus(c, true));
        Assert.That(rig.Controller.Focus(b, true), Is.True);
        Assert.That(rig.Controller.Focused, Is.SameAs(c));
        Assert.That(rig.Changes, Is.EqualTo(new Element[] { c }));
        Assert.That(rig.Events, Is.EqualTo(new[] { "blur:a", "blur:b", "focus:c" }));
        Assert.That(FocusedCount(rig.Doc), Is.EqualTo(1));
    }

    /// <summary>Focus handler in focus moving focus stops changed.</summary>
    [Test]
    public void Focus_HandlerInFocus_MovingFocus_StopsChanged()
    {
        Rig rig = Build("<html><body><button id=a>1</button><button id=b>2</button><button id=c>3</button></body></html>");
        Element a = rig.ById("a"), b = rig.ById("b"), c = rig.ById("c");
        rig.Controller.Focus(a, true);
        rig.Changes.Clear();
        Log(rig, "a", "b", "c");
        b.AddEventListener("focus", _ => rig.Controller.Focus(c, true));
        Assert.That(rig.Controller.Focus(b, true), Is.True);
        Assert.That(rig.Controller.Focused, Is.SameAs(c));
        Assert.That(rig.Changes, Is.EqualTo(new Element[] { c }));
        Assert.That(rig.Events, Is.EqualTo(new[] { "blur:a", "focus:b", "blur:b", "focus:c" }));
        Assert.That(FocusedCount(rig.Doc), Is.EqualTo(1));
    }

    /// <summary>Blur clears state fires blur then changed.</summary>
    [Test]
    public void Blur_ClearsStateFiresBlurThenChanged()
    {
        Rig rig = Build("<html><body><button id=a>1</button></body></html>");
        rig.Controller.Focus(rig.ById("a"), true);
        Log(rig, "a");
        rig.Events.Clear();
        rig.Changes.Clear();
        rig.Controller.Blur();
        Assert.That(rig.Controller.Focused, Is.Null);
        Assert.That(rig.ById("a").State & (ElementState.Focus | ElementState.FocusVisible), Is.EqualTo(ElementState.None));
        Assert.That(rig.Events, Is.EqualTo(new[] { "blur:a" }));
        Assert.That(rig.Changes.Count, Is.EqualTo(1));
        Assert.That(rig.Changes[0], Is.Null);
    }

    /// <summary>Blur without focus does nothing.</summary>
    [Test]
    public void Blur_WithoutFocus_DoesNothing()
    {
        Rig rig = Build("<html><body><button id=a>1</button></body></html>");
        Log(rig, "a");
        rig.Controller.Blur();
        Assert.That(rig.Events, Is.Empty);
        Assert.That(rig.Changes, Is.Empty);
    }

    /// <summary>Blur handler refocusing stops changed.</summary>
    [Test]
    public void Blur_HandlerRefocusing_StopsChanged()
    {
        Rig rig = Build("<html><body><button id=a>1</button><button id=b>2</button></body></html>");
        rig.Controller.Focus(rig.ById("a"), true);
        rig.Changes.Clear();
        rig.ById("a").AddEventListener("blur", _ => rig.Controller.Focus(rig.ById("b"), true));
        rig.Controller.Blur();
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("b")));
        Assert.That(rig.Changes, Is.EqualTo(new Element[] { rig.ById("b") }));
    }

    /// <summary>Refresh first call focuses autofocus.</summary>
    [Test]
    public void Refresh_FirstCall_FocusesAutofocus()
    {
        Rig rig = Build("<html><body><button id=a>1</button><button id=b autofocus>2</button></body></html>");
        Assert.That(rig.Controller.Refresh(), Is.True);
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("b")));
        Assert.That(rig.ById("b").State & ElementState.FocusVisible, Is.Not.EqualTo(0));
    }

    /// <summary>Refresh first call without autofocus focuses nothing.</summary>
    [Test]
    public void Refresh_FirstCallWithoutAutofocus_FocusesNothing()
    {
        Rig rig = Build("<html><body><button id=a>1</button></body></html>");
        Assert.That(rig.Controller.Refresh(), Is.False);
        Assert.That(rig.Controller.Focused, Is.Null);
    }

    /// <summary>Refresh first autofocus disabled focuses next autofocus.</summary>
    [Test]
    public void Refresh_FirstAutofocusDisabled_FocusesNextAutofocus()
    {
        Rig rig = Build("<html><body><button id=a autofocus disabled>1</button><button id=b autofocus>2</button></body></html>");
        Assert.That(rig.Controller.Refresh(), Is.True);
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("b")));
    }

    /// <summary>Refresh second call does not refocus autofocus.</summary>
    [Test]
    public void Refresh_SecondCall_DoesNotRefocusAutofocus()
    {
        Rig rig = Build("<html><body><button id=a autofocus>1</button></body></html>");
        rig.Controller.Refresh();
        rig.Controller.Blur();
        Assert.That(rig.Controller.Refresh(), Is.False);
        Assert.That(rig.Controller.Focused, Is.Null);
    }

    /// <summary>Refresh unchanged focus allocates nothing.</summary>
    [Test]
    public void Refresh_UnchangedFocus_AllocatesNothing()
    {
        Rig rig = Build("<html><body><button id=a>1</button></body></html>");
        rig.Controller.Focus(rig.ById("a"), true);
        rig.Changes.Clear();
        Assert.That(rig.Controller.Refresh(), Is.False);
        Assert.That(rig.Changes, Is.Empty);
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("a")));
    }

    /// <summary>Refresh focused disabled meanwhile blurs.</summary>
    [Test]
    public void Refresh_FocusedDisabledMeanwhile_Blurs()
    {
        Rig rig = Build("<html><body><button id=a>1</button></body></html>");
        rig.Controller.Focus(rig.ById("a"), true);
        rig.ById("a").SetAttribute("disabled", "");
        Assert.That(rig.Controller.Refresh(), Is.True);
        Assert.That(rig.Controller.Focused, Is.Null);
        Assert.That(rig.ById("a").State & ElementState.Focus, Is.EqualTo(ElementState.None));
    }

    /// <summary>Refresh focused hidden meanwhile blurs.</summary>
    [Test]
    public void Refresh_FocusedHiddenMeanwhile_Blurs()
    {
        Rig rig = Build("<html><body><button id=a>1</button></body></html>");
        rig.Controller.Focus(rig.ById("a"), true);
        TestStyles.Set(rig.ById("a"), new ComputedStyle { Display = Display.None }, isRendered: false);
        Assert.That(rig.Controller.Refresh(), Is.True);
        Assert.That(rig.Controller.Focused, Is.Null);
    }

    /// <summary>Refresh focused tabindex minus one stays.</summary>
    [Test]
    public void Refresh_FocusedTabindexMinusOne_Stays()
    {
        Rig rig = Build("<html><body><button id=a>1</button></body></html>");
        rig.Controller.Focus(rig.ById("a"), true);
        rig.ById("a").SetAttribute("tabindex", "-1");
        rig.Controller.Refresh();
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("a")));
    }

    /// <summary>Refresh focused removed from document blurs.</summary>
    [Test]
    public void Refresh_FocusedRemovedFromDocument_Blurs()
    {
        Rig rig = Build("<html><body><button id=a>1</button></body></html>");
        Element a = rig.ById("a");
        rig.Controller.Focus(a, true);
        a.Remove();
        Assert.That(rig.Controller.Refresh(), Is.True);
        Assert.That(rig.Controller.Focused, Is.Null);
        Assert.That(a.State & ElementState.Focus, Is.EqualTo(ElementState.None));
    }

    /// <summary>Refresh focused subtree removed blurs.</summary>
    [Test]
    public void Refresh_FocusedSubtreeRemoved_Blurs()
    {
        Rig rig = Build("<html><body><div id=w><button id=a>1</button></div></body></html>");
        rig.Controller.Focus(rig.ById("a"), true);
        rig.ById("w").Remove();
        Assert.That(rig.Controller.Refresh(), Is.True);
        Assert.That(rig.Controller.Focused, Is.Null);
    }

    /// <summary>Refresh dialog opens focuses first focusable keeps visible flag.</summary>
    [Test]
    public void Refresh_DialogOpens_FocusesFirstFocusable_KeepsVisibleFlag()
    {
        Rig rig = Build("<html><body><button id=a>1</button><dialog id=d><button id=x>1</button><button id=y>2</button></dialog></body></html>");
        rig.Controller.Focus(rig.ById("a"), false);
        rig.ById("d").SetAttribute("open", "");
        Assert.That(rig.Controller.Refresh(), Is.True);
        Assert.That(rig.Controller.Modal, Is.SameAs(rig.ById("d")));
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("x")));
        Assert.That(rig.ById("x").State & ElementState.FocusVisible, Is.EqualTo(ElementState.None));
    }

    /// <summary>Refresh dialog opens prefers autofocus inside.</summary>
    [Test]
    public void Refresh_DialogOpens_PrefersAutofocusInside()
    {
        Rig rig = Build("<html><body><button id=a>1</button><dialog id=d><button id=x>1</button><button id=y autofocus>2</button></dialog></body></html>");
        rig.Controller.Focus(rig.ById("a"), true);
        rig.ById("d").SetAttribute("open", "");
        rig.Controller.Refresh();
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("y")));
    }

    /// <summary>Refresh dialog opens without focus uses visible.</summary>
    [Test]
    public void Refresh_DialogOpensWithoutFocus_UsesVisible()
    {
        Rig rig = Build("<html><body><dialog id=d><button id=x>1</button></dialog></body></html>");
        rig.ById("d").SetAttribute("open", "");
        Assert.That(rig.Controller.Refresh(), Is.True);
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("x")));
        Assert.That(rig.ById("x").State & ElementState.FocusVisible, Is.Not.EqualTo(0));
    }

    /// <summary>Refresh dialog without focusable blurs.</summary>
    [Test]
    public void Refresh_DialogWithoutFocusable_Blurs()
    {
        Rig rig = Build("<html><body><button id=a>1</button><dialog id=d><p>text</p></dialog></body></html>");
        rig.Controller.Focus(rig.ById("a"), true);
        rig.ById("d").SetAttribute("open", "");
        Assert.That(rig.Controller.Refresh(), Is.True);
        Assert.That(rig.Controller.Focused, Is.Null);
        Assert.That(rig.Controller.Modal, Is.SameAs(rig.ById("d")));
    }

    /// <summary>Refresh dialog closes restores previous focus.</summary>
    [Test]
    public void Refresh_DialogCloses_RestoresPreviousFocus()
    {
        Rig rig = Build("<html><body><button id=a>1</button><dialog id=d><button id=x>1</button></dialog></body></html>");
        rig.Controller.Focus(rig.ById("a"), true);
        rig.ById("d").SetAttribute("open", "");
        rig.Controller.Refresh();
        rig.ById("d").RemoveAttribute("open");
        Assert.That(rig.Controller.Refresh(), Is.True);
        Assert.That(rig.Controller.Modal, Is.Null);
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("a")));
    }

    /// <summary>Refresh dialog in dialog restores in order.</summary>
    [Test]
    public void Refresh_DialogInDialog_RestoresInOrder()
    {
        Rig rig = Build("<html><body><button id=a>1</button><dialog id=d1><button id=x>1</button><dialog id=d2><button id=y>2</button></dialog></dialog></body></html>");
        rig.Controller.Focus(rig.ById("a"), true);
        rig.ById("d1").SetAttribute("open", "");
        rig.Controller.Refresh();
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("x")));
        rig.ById("d2").SetAttribute("open", "");
        rig.Controller.Refresh();
        Assert.That(rig.Controller.Modal, Is.SameAs(rig.ById("d2")));
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("y")));
        rig.ById("d2").RemoveAttribute("open");
        rig.Controller.Refresh();
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("x")));
        rig.ById("d1").RemoveAttribute("open");
        rig.Controller.Refresh();
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("a")));
    }

    /// <summary>Refresh remembered removed meanwhile blurs on close.</summary>
    [Test]
    public void Refresh_RememberedRemovedMeanwhile_BlursOnClose()
    {
        Rig rig = Build("<html><body><button id=a>1</button><dialog id=d><button id=x>1</button></dialog></body></html>");
        Element a = rig.ById("a");
        rig.Controller.Focus(a, true);
        rig.ById("d").SetAttribute("open", "");
        rig.Controller.Refresh();
        a.Remove();
        rig.ById("d").RemoveAttribute("open");
        rig.Controller.Refresh();
        Assert.That(rig.Controller.Focused, Is.Null);
    }

    /// <summary>Refresh remembered disabled meanwhile blurs on close.</summary>
    [Test]
    public void Refresh_RememberedDisabledMeanwhile_BlursOnClose()
    {
        Rig rig = Build("<html><body><button id=a>1</button><dialog id=d><button id=x>1</button></dialog></body></html>");
        Element a = rig.ById("a");
        rig.Controller.Focus(a, true);
        rig.ById("d").SetAttribute("open", "");
        rig.Controller.Refresh();
        a.SetAttribute("disabled", "");
        rig.ById("d").RemoveAttribute("open");
        rig.Controller.Refresh();
        Assert.That(rig.Controller.Focused, Is.Null);
    }

    /// <summary>Refresh dialog removed from document restores.</summary>
    [Test]
    public void Refresh_DialogRemovedFromDocument_Restores()
    {
        Rig rig = Build("<html><body><button id=a>1</button><dialog id=d><button id=x>1</button></dialog></body></html>");
        Element dialog = rig.ById("d");
        rig.Controller.Focus(rig.ById("a"), true);
        dialog.SetAttribute("open", "");
        rig.Controller.Refresh();
        dialog.Remove();
        Assert.That(rig.Controller.Refresh(), Is.True);
        Assert.That(rig.Controller.Modal, Is.Null);
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("a")));
    }

    /// <summary>Focus outside dialog is refused while open.</summary>
    [Test]
    public void Focus_OutsideDialog_IsRefusedWhileOpen()
    {
        Rig rig = Build("<html><body><button id=a>1</button><dialog id=d><button id=x>1</button></dialog></body></html>");
        rig.ById("d").SetAttribute("open", "");
        rig.Controller.Refresh();
        Assert.That(rig.Controller.Focus(rig.ById("a"), true), Is.False);
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("x")));
    }

    /// <summary>Focus on dialog itself is refused.</summary>
    [Test]
    public void Focus_OnDialogItself_IsRefused()
    {
        Rig rig = Build("<html><body><dialog id=d tabindex=\"0\"><button id=x>1</button></dialog></body></html>");
        rig.ById("d").SetAttribute("open", "");
        rig.Controller.Refresh();
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("d")));
        Assert.That(rig.Controller.Focus(rig.ById("d"), true), Is.False);
    }

    /// <summary>Refresh no dialog no change when focus inside.</summary>
    [Test]
    public void Refresh_NoDialog_NoChange_WhenFocusInside()
    {
        Rig rig = Build("<html><body><button id=a>1</button></body></html>");
        rig.Controller.Focus(rig.ById("a"), true);
        Assert.That(rig.Controller.Refresh(), Is.False);
        Assert.That(rig.Controller.Refresh(), Is.False);
    }

    /// <summary>Refresh first call with dialog open ignores page autofocus.</summary>
    [Test]
    public void Refresh_FirstCallWithDialogOpen_IgnoresPageAutofocus()
    {
        Rig rig = Build("<html><body><button id=a autofocus>1</button><dialog id=d><button id=x>1</button></dialog></body></html>");
        rig.ById("d").SetAttribute("open", "");
        rig.Controller.Refresh();
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("x")));
    }

    /// <summary>Focus preserves other state bits.</summary>
    [Test]
    public void Focus_PreservesOtherStateBits()
    {
        Rig rig = Build("<html><body><button id=a>1</button></body></html>");
        Element a = rig.ById("a");
        a.State |= ElementState.Hover;
        rig.Controller.Focus(a, true);
        rig.Controller.Blur();
        Assert.That(a.State & ElementState.Hover, Is.Not.EqualTo(0));
        Assert.That(a.State & ElementState.Focus, Is.EqualTo(ElementState.None));
    }

    /// <summary>Seeded fuzz: random Calls Keeps At Most One Focus - never throws and stays bounded.</summary>
    [Test]
    public void SeededFuzz_RandomCalls_KeepsAtMostOneFocus()
    {
        Rig rig = Build("<html><body><button id=a>1</button><button id=b>2</button><button id=c disabled>3</button><div id=d tabindex=\"0\">4</div><dialog id=g><button id=x>1</button><button id=y autofocus>2</button></dialog></body></html>");
        Element[] pool = [rig.ById("a"), rig.ById("b"), rig.ById("c"), rig.ById("d"), rig.ById("x"), rig.ById("y"), null];
        var random = new Random(20261223);
        for (int i = 0; i < 2000; i++)
        {
            switch (random.Next(5))
            {
                case 0: rig.Controller.Focus(pool[random.Next(pool.Length)], random.Next(2) == 0); break;
                case 1: rig.Controller.Blur(); break;
                case 2: rig.Controller.Refresh(); break;
                case 3: rig.ById("g").ToggleAttribute("open", random.Next(2) == 0); break;
                case 4: rig.Controller.Refresh(); break;
            }
            Assert.That(FocusedCount(rig.Doc), Is.LessThanOrEqualTo(1), "call " + i);
            if (rig.Controller.Focused != null)
                Assert.That(rig.Controller.Focused.State & ElementState.Focus, Is.Not.EqualTo(0), "call " + i);
        }
    }

    /// <summary>Load test thousands of elements complete.</summary>
    [Test]
    public void LoadTest_ThousandsOfElements_Complete()
    {
        var html = new System.Text.StringBuilder("<html><body>");
        for (int i = 0; i < 3000; i++) html.Append("<button id=b" + i + ">x</button>");
        html.Append("<dialog id=d><button id=x>1</button></dialog></body></html>");
        Rig rig = Build(html.ToString());
        for (int i = 0; i < 3000; i += 997)
        {
            Assert.That(rig.Controller.Focus(rig.ById("b" + i), true), Is.True);
            Assert.That(rig.Controller.Refresh(), Is.False);
        }
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("b2991")));
        rig.ById("d").SetAttribute("open", "");
        Assert.That(rig.Controller.Refresh(), Is.True);
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("x")));
        rig.ById("d").RemoveAttribute("open");
        Assert.That(rig.Controller.Refresh(), Is.True);
        Assert.That(rig.Controller.Focused, Is.SameAs(rig.ById("b2991")));
    }
}
