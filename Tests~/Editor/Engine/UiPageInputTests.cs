using System.Collections.Generic;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>Input on whole pages, from device px to events and focus.</summary>
internal sealed class UiPageInputTests
{
    private static readonly string[] ExpectedClickReachesListenersAndTheGame = new[] { "a" };
    private static readonly string[] ExpectedSubmitClicksTheFocus = new[] { "b" };
    private static readonly string[] ExpectedTabVisitsControlsInTheOrderOfThePage = new[] { "d", "a", "c", "d", "c" };
    private const string Css = "body { margin: 0 } button { position: absolute; width: 100px; height: 50px; border: 0; padding: 0 }"
        + " #a { left: 0; top: 0 } #b { left: 200px; top: 0 } #c { left: 0; top: 200px } .gone { display: none }";

    private const string Buttons = "<button id=a><span id=in>A</span></button><button id=b>B</button><button id=c>C</button>";

    private readonly List<string> activated = [];

    /// <summary>Open.</summary>
    private UiPage Open(string body, string bodyAttributes = "", string css = "", int width = 1000, int height = 600)
    {
        activated.Clear();
        var loader = new MemoryLoader().Add("t.html", $"<!doctype html><html><head><title>t</title><meta name=viewport content='width={width},height={height}'><style>{Css}{css}</style></head><body {bodyAttributes}>{body}</body></html>");
        var page = UiPage.Load("t.html", loader, new NoImages());
        page.Activated += (_, args) => activated.Add(args.Element.Id);
        page.SetViewport(width, height);
        page.Update(0);
        return page;
    }

    /// <summary>Reads the element by id.</summary>
    private static Element Get(UiPage page, string id) => page.Document.GetElementById(id);

    /// <summary>Click.</summary>
    private static void Click(UiPage page, float x, float y)
    {
        page.PointerMove(x, y);
        page.PointerDown(0);
        page.PointerUp(0);
        page.Update(0);
    }

    [Test] public void AnElementCanBeFocusedRightAfterItIsShown()
    {
        var page = Open("<div id=screen hidden><button id=a>A</button></div>");
        Assert.IsFalse(page.Focus(Get(page, "a")));
        Get(page, "screen").Hidden = false;
        Assert.IsTrue(page.Focus(Get(page, "a")));
        Assert.IsTrue(page.Update(0), "The change still has to be drawn.");
        Assert.IsFalse(page.Update(0));
    }

    [Test] public void AHiddenChangeBeforeAFailedFocusIsStillDrawn()
    {
        var page = Open("<div id=screen>x</div><button id=a disabled>A</button>");
        Get(page, "screen").Hidden = true;
        Assert.IsFalse(page.Focus(Get(page, "a")));
        Assert.IsTrue(page.Update(0));
    }

    [Test] public void HoverIsReportedWithoutMovingTheFocus()
    {
        var page = Open(Buttons + "<button id=d disabled style='left: 400px'>D</button>");
        var hovered = new List<string>();
        page.HoverChanged += (_, args) => hovered.Add(args.Element?.Id);
        page.PointerMove(10, 10);
        page.PointerMove(60, 30);
        page.PointerMove(210, 10);
        page.PointerMove(410, 10);
        page.PointerMove(10, 10);
        page.PointerLeave();
        Assert.AreEqual(new[] { "a", "b", null, "a", null }, hovered.ToArray());
        Assert.IsNull(page.FocusedElement);
    }

    [Test] public void ADialogCanAskForFocusOnHoverAlone()
    {
        var page = Open("<button id=a>A</button><dialog id=ask data-focus-on-hover style='position: fixed; inset: 0; margin: 0; padding: 0; border: 0'><button id=b autofocus>B</button><button id=c>C</button></dialog>");
        page.PointerMove(10, 10);
        Assert.IsNull(page.FocusedElement);
        Get(page, "ask").SetAttribute("open", "");
        page.Update(0);
        page.PointerMove(10, 210);
        Assert.AreEqual("c", page.FocusedElement.Id);
    }

    [Test] public void ClickReachesListenersAndTheGame()
    {
        var page = Open(Buttons);
        var heard = new List<string>();
        Get(page, "a").AddEventListener("click", e => heard.Add(e.Target.Id));
        Click(page, 90, 40);
        Assert.AreEqual(ExpectedClickReachesListenersAndTheGame, heard);
        Assert.AreEqual(ExpectedClickReachesListenersAndTheGame, activated);
    }

    [Test] public void PreventedClickActivatesNothing()
    {
        var page = Open(Buttons);
        page.Document.Body.AddEventListener("click", e => e.PreventDefault());
        Click(page, 90, 40);
        Assert.IsEmpty(activated);
    }

    [Test] public void DisabledButtonDoesNothing()
    {
        var page = Open("<button id=a disabled>A</button>");
        Click(page, 90, 40);
        Assert.IsEmpty(activated);
        Assert.IsNull(page.FocusedElement);
    }

    /// <summary>Only the area outside rounded corners is not part of a button.</summary>
    [TestCase(50, 10, true)]
    [TestCase(20, 25, true)]
    [TestCase(8, 8, true)]
    [TestCase(3, 3, false)]
    [TestCase(97, 3, false)]
    [TestCase(97, 47, false)]
    [TestCase(3, 47, false)]
    public void OnlyTheAreaOutsideRoundedCornersIsNotPartOfAButton(float x, float y, bool isInside)
    {
        var page = Open("<button id=a>A</button>", css: "#a { border-radius: 20px }");
        Assert.AreEqual(isInside ? "a" : null, page.HitTest(x, y)?.Id);
    }

    [Test] public void FocusWithinFollowsTheFocusThroughItsAncestors()
    {
        var page = Open("<div id=d><button id=a>A</button></div><button id=b>B</button>", css: "#d:focus-within { width: 300px } #d { width: 10px }");
        float Width() => Get(page, "d").GetBox().Width;
        page.Focus(Get(page, "a"));
        page.Update(0);
        Assert.AreEqual(300f, Width());
        Get(page, "a").Remove();
        page.Update(0);
        Assert.AreEqual(10f, Width(), "Also when the focused element is removed.");
    }

    [Test] public void HoverStylesShowAfterTheNextUpdate()
    {
        var page = Open(Buttons, css: "#b:hover { width: 300px }");
        page.PointerMove(210, 10);
        Assert.IsTrue(page.Update(0));
        Assert.AreEqual(300f, Get(page, "b").GetBox().Width);
    }

    [Test] public void HoverFollowsContentThatMovesAway()
    {
        var page = Open(Buttons);
        page.PointerMove(10, 10);
        page.Update(0);
        Get(page, "a").SetStyle("left", "500px");
        page.Update(0);
        Assert.IsFalse(Get(page, "a").State.HasFlag(ElementState.Hover));
    }

    [Test] public void FocusOnHoverIsAnOptionOfTheBody()
    {
        var page = Open(Buttons);
        page.PointerMove(210, 10);
        Assert.IsNull(page.FocusedElement);
        page = Open(Buttons, "data-focus-on-hover");
        page.PointerMove(210, 10);
        Assert.AreEqual("b", page.FocusedElement.Id);
        Assert.IsTrue(page.FocusedElement.State.HasFlag(ElementState.FocusVisible));
    }

    [Test] public void NavigationStartsAtTheFirstControlAndStopsAtTheEdge()
    {
        var page = Open(Buttons);
        Assert.IsTrue(page.Navigate(NavDirection.Down));
        Assert.AreEqual("a", page.FocusedElement.Id);
        Assert.IsFalse(page.Navigate(NavDirection.Left));
        Assert.IsTrue(page.Navigate(NavDirection.Right));
        Assert.AreEqual("b", page.FocusedElement.Id);
        page.Navigate(NavDirection.Left);
        page.Navigate(NavDirection.Down);
        Assert.AreEqual("c", page.FocusedElement.Id);
    }

    [Test] public void NavigationHintsComeFirst()
    {
        var page = Open("<button id=a autofocus data-nav-right=c data-nav-down=none>A</button><button id=b>B</button><button id=c>C</button>");
        Assert.AreEqual("a", page.FocusedElement.Id);
        Assert.IsFalse(page.Navigate(NavDirection.Down));
        page.Navigate(NavDirection.Right);
        Assert.AreEqual("c", page.FocusedElement.Id);
    }

    [Test] public void SubmitClicksTheFocus()
    {
        var page = Open(Buttons);
        Assert.IsFalse(page.Submit());
        page.Focus(Get(page, "b"), true);
        Assert.IsTrue(page.Submit());
        Assert.AreEqual(ExpectedSubmitClicksTheFocus, activated);
    }

    private const string Dialog = "<button id=a commandfor=d command=show-modal>A</button><button id=b>B</button>"
        + "<dialog id=d><button id=yes>Y</button><button id=no commandfor=d command=close>N</button></dialog>";

    private const string DialogCss = "#yes { left: 0; top: 0 } #no { left: 200px; top: 0 } #d { left: 0; top: 300px; width: 600px; height: 100px; margin: 0; padding: 0; border: 0; transform: none }";

    [Test] public void ButtonsOpenAndCloseDialogsWithoutCode()
    {
        var page = Open(Dialog, css: DialogCss);
        page.Focus(Get(page, "a"), true);
        page.Submit();
        page.Update(0);
        Assert.AreEqual("d", page.ModalRoot.Id);
        Assert.AreEqual("yes", page.FocusedElement.Id);
        page.Navigate(NavDirection.Right);
        page.Submit();
        page.Update(0);
        Assert.IsNull(page.ModalRoot);
        Assert.AreEqual("a", page.FocusedElement.Id);
    }

    [Test] public void OpenDialogBlocksTheRest()
    {
        var page = Open(Dialog, css: DialogCss);
        Get(page, "d").SetAttribute("open", "");
        page.Update(0);
        Assert.IsNull(page.HitTest(210, 10));
        Click(page, 210, 10);
        Assert.IsEmpty(activated);
        page.Navigate(NavDirection.Up);
        Assert.AreEqual("yes", page.FocusedElement.Id);
        Assert.IsFalse(page.Focus(Get(page, "b"), true));
    }

    [Test] public void CancelClosesTheDialogUnlessPrevented()
    {
        var page = Open(Dialog, css: DialogCss);
        var dialog = Get(page, "d");
        dialog.SetAttribute("open", "");
        page.Update(0);
        System.Action<UiEvent> stay = e => e.PreventDefault();
        dialog.AddEventListener("cancel", stay);
        Assert.IsTrue(page.Cancel());
        Assert.IsTrue(dialog.HasAttribute("open"));
        dialog.RemoveEventListener("cancel", stay);
        page.Cancel();
        Assert.IsFalse(dialog.HasAttribute("open"));
    }

    [Test] public void CancelClicksTheNamedButton()
    {
        var page = Open(Dialog, "data-cancel=a", DialogCss);
        Assert.IsTrue(page.Cancel());
        Assert.IsTrue(Get(page, "d").HasAttribute("open"));
        Assert.IsFalse(Open(Buttons).Cancel());
    }

    [Test] public void PositionsAreInDevicePixels()
    {
        const string viewport = "<meta name=viewport content='width=1000,height=600'>";
        var loader = new MemoryLoader().Add("t.html", $"<!doctype html><html><head><title>t</title>{viewport}<style>{Css}</style></head><body>{Buttons}</body></html>");
        var page = UiPage.Load("t.html", loader, new NoImages());
        page.SetViewport(2000, 1200);
        page.Update(0);
        Assert.AreEqual(2f, page.Scale);
        Assert.AreEqual("b", page.HitTest(590, 90).Id);
        Assert.AreNotEqual("b", page.HitTest(190, 90)?.Id);
    }

    [Test] public void WheelAndFocusScrollAList()
    {
        const string list = "<div id=l style='height:100px;overflow-y:auto'><div style='height:900px;position:relative'><button id=a>A</button><button id=c style='top:700px'>C</button></div></div>";
        var page = Open(list);
        page.PointerMove(10, 90);
        page.Wheel(0, 60);
        Assert.AreEqual(60f, Get(page, "l").GetBox().ScrollY);
        page.Focus(Get(page, "c"), true);
        Assert.AreEqual(650f, Get(page, "l").GetBox().ScrollY);
        page.Update(0);
        Get(page, "c").SetAttribute("title", "x");
        page.Update(0);
        Assert.AreEqual(650f, Get(page, "l").GetBox().ScrollY);
    }

    [Test] public void ADisabledControlGetsNoClickFromTheKeyboardOrTheBackKey()
    {
        var page = Open("<button id=a disabled>A</button><button id=b>B</button>", "data-cancel=a");
        int clicks = 0;
        Get(page, "a").AddEventListener("click", _ => clicks++);
        Get(page, "b").AddEventListener("click", _ => clicks += 10);
        page.Cancel();
        Assert.AreEqual(0, clicks);
        Assert.IsTrue(page.Focus(Get(page, "b")));
        Get(page, "b").SetAttribute("disabled", "");
        page.Submit();
        Assert.AreEqual(0, clicks);
        Assert.IsEmpty(activated);
    }

    [Test] public void ADialogOpenedByAFocusListenerTakesTheFocusAtOnce()
    {
        var page = Open("<div id=screen hidden><button id=a autofocus>A</button></div><button id=b>B</button><dialog id=d><button id=in-dialog>C</button></dialog>");
        page.Focus(Get(page, "b"));
        Get(page, "b").AddEventListener("blur", _ => Get(page, "d").SetAttribute("open", ""));
        Get(page, "b").Hidden = true;
        page.Update(0);
        Assert.AreSame(Get(page, "in-dialog"), page.FocusedElement);
    }

    [Test] public void FocusWithinMovesAlongWithTheFocusedElement()
    {
        var page = Open("<div id=one><button id=a>A</button></div><div id=two></div>", css: "#one:focus-within, #two:focus-within { width: 7px }");
        page.Focus(Get(page, "a"));
        Get(page, "two").AppendChild(Get(page, "a"));
        page.Update(0);
        Assert.AreEqual(0, (int)(Get(page, "one").State & ElementState.FocusWithin));
        Assert.AreNotEqual(0, (int)(Get(page, "two").State & ElementState.FocusWithin));
    }

    /// <summary>A label clicks a control that is skipped by navigation.</summary>
    [TestCase("<label id=l style='display: block; width: 300px; height: 100px'><input id=i type=checkbox tabindex=-1 style='width: 10px; height: 10px'>text</label>")]
    [TestCase("<label id=l for=i style='display: block; width: 300px; height: 100px'>text</label><input id=i type=checkbox tabindex=-1>")]
    public void ALabelClicksAControlThatIsSkippedByNavigation(string body)
    {
        var page = Open(body);
        Click(page, 200, 60);
        Assert.IsTrue(Get(page, "i").HasAttribute("checked"));
        Assert.AreEqual("i", page.FocusedElement?.Id);
    }

    [Test] public void ALabelForSomethingThatIsNoControlDoesNothing()
    {
        var page = Open("<label for=i style='display: block; width: 300px; height: 100px'>text</label><label id=i>other</label>");
        Click(page, 200, 60);
        Assert.IsEmpty(activated);
    }

    [Test] public void NavigationSkipsNegativeTabIndexButClicksDoNot()
    {
        var page = Open(Buttons);
        Get(page, "b").SetAttribute("tabindex", "-1");
        page.Update(0);
        page.Focus(Get(page, "a"));
        Assert.IsFalse(page.Navigate(NavDirection.Right));
        Click(page, 210, 10);
        Assert.AreEqual(ExpectedSubmitClicksTheFocus, activated.ToArray());
        Assert.AreEqual("b", page.FocusedElement.Id);
    }

    [Test] public void InputBeforeTheFirstSizeIsHarmless()
    {
        var loader = new MemoryLoader().Add("t.html", "<html><head><title>t</title></head><body><button id=a>A</button></body></html>");
        var page = UiPage.Load("t.html", loader, new NoImages());
        page.PointerMove(0, 0);
        page.Wheel(0, 100);
        Assert.IsNull(page.HitTest(0, 0));
        page.SetViewport(1000, 600);
        page.Update(0);
        page.PointerMove(0, 0);
        page.Wheel(0, 100);
    }

    [Test] public void APreventedPressNeitherFocusesNorDrags()
    {
        var page = Open("<input id=r type=range value=50 style='position: absolute; left: 0; top: 0; width: 200px; height: 20px'>");
        Get(page, "r").AddEventListener("pointerdown", e => e.PreventDefault());
        page.PointerMove(10, 10);
        page.PointerDown(0);
        page.PointerMove(150, 10);
        page.PointerUp(0);
        Assert.IsNull(page.FocusedElement);
        Assert.AreEqual("50", Get(page, "r").GetAttribute("value"));
    }

    [Test] public void TabVisitsControlsInTheOrderOfThePage()
    {
        var page = Open("<button id=a>A</button><button id=b tabindex=-1>B</button><button id=c>C</button><input id=d type=checkbox tabindex=1>");
        var visited = new List<string>();
        for (int i = 0; i < 4; i++) { page.MoveFocus(); visited.Add(page.FocusedElement.Id); }
        page.MoveFocus(backwards: true);
        visited.Add(page.FocusedElement.Id);
        Assert.AreEqual(ExpectedTabVisitsControlsInTheOrderOfThePage, visited.ToArray());
    }

    [Test] public void AutofocusIsHeardByListenersConnectedAfterPreparing()
    {
        var loader = new MemoryLoader().Add("t.html", "<html><head><title>t</title></head><body><button id=a autofocus>A</button></body></html>");
        var page = UiPage.Load("t.html", loader, new NoImages());
        page.SetViewport(1000, 600);
        page.Prepare(0);
        Assert.IsNotNull(page.RootBox);
        Element focused = null;
        page.FocusChanged += (_, args) => focused = args.Element;
        Assert.IsTrue(page.Update(0));
        Assert.IsNotNull(focused);
        Assert.AreEqual("a", focused.Id);
        Assert.IsFalse(page.Update(0));
    }

    [Test] public void ADragIsKnownUntilTheButtonIsReleased()
    {
        var page = Open("<input id=r type=range value=50 style='position: absolute; left: 0; top: 0; width: 200px; height: 20px'>");
        page.PointerMove(100, 10);
        Assert.IsFalse(page.IsDragging);
        page.PointerDown(0);
        Assert.IsTrue(page.IsDragging);
        page.PointerMove(-500, 900);
        page.PointerUp(0);
        Assert.IsFalse(page.IsDragging);
        Assert.AreEqual("0", Get(page, "r").GetAttribute("value"));
    }

    /// <summary>A number field holds a number inside its limits.</summary>
    [TestCase("1..2--3", "")]
    [TestCase("-1.5", "-1.5")]
    [TestCase("12 px", "12")]
    [TestCase("500", "100")]
    [TestCase("-500", "-10")]
    [TestCase("-", "")]
    public void ANumberFieldHoldsANumberInsideItsLimits(string typed, string expected)
    {
        var page = Open("<input id=i type=number min=-10 max=100>");
        page.Focus(Get(page, "i"));
        page.TypeText(typed);
        page.Blur();
        Assert.AreEqual(expected, Get(page, "i").GetAttribute("value") ?? "");
    }

    [Test] public void TheCursorIsThatOfWhatIsUnderThePointer()
    {
        var page = Open("<div style='position: absolute; left: 0; top: 0; width: 100px; height: 20px; cursor: grab'></div>");
        Assert.IsNull(page.Cursor);
        page.PointerMove(10, 10);
        Assert.AreEqual("grab", page.Cursor);
    }
}
