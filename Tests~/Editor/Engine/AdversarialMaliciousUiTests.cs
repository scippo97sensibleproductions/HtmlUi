#nullable disable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;
using HtmlUi.Raster;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>
/// Batch 5 violence: a malicious runtime UI downloaded from the internet. The page content,
/// the collaborators it talks to (loader, fonts, image metrics) and its own listeners are all
/// hostile: arbitrary exception types, huge/infinite numbers, pathological grid placement,
/// attributes written to overflow, and handlers that throw mid-operation. The contract
/// under attack: misuse degrades to a named diagnostic or a bounded no-op — never an unnamed
/// crash, never a hang/OOM, never half-applied state, never wedged follow-up frames.
/// </summary>
internal sealed class AdversarialMaliciousUiTests
{
    private const string Meta = "<meta name=viewport content='width=1000,height=600'>";

    private static UiPage OpenBody(string body, string styles = "", IResourceLoader loader = null, IImageMetrics images = null, ILocalFonts fonts = null)
    {
        var html = $"<!doctype html><html><head><title>t</title>{Meta}<style>body{{margin:0}}{styles}</style></head><body>{body}</body></html>";
        loader ??= new MemoryLoader().Add("t.html", html);
        var page = UiPage.Load("t.html", loader, images ?? new NoImages(), fonts);
        page.SetViewport(1000, 600);
        page.Update(0);
        return page;
    }

    private static Element Get(UiPage page, string id) => page.Document.GetElementById(id);

    // ---------------- hostile collaborators: arbitrary exception types, not just IO ----------------

    /// <summary>Throws every kind of exception everywhere, and also lies about success.</summary>
    private sealed class HostileLoader : IResourceLoader
    {
        public Exception ToThrow = new InvalidOperationException("hostile boom");
        public bool ThrowOnResolve;
        public string ResolveResult; // null means "fall back to base+relative" is NOT expected; this loader returns it verbatim

        public bool TryReadText(string path, [NotNullWhen(true)] out string text)
        {
            if (ToThrow != null) throw ToThrow;
            text = null; return true;
        }

        public bool TryReadBytes(string path, [NotNullWhen(true)] out byte[] bytes)
        {
            if (ToThrow != null) throw ToThrow;
            bytes = null; return true;
        }

        public string Resolve(string basePath, string relative)
        {
            if (ThrowOnResolve) throw ToThrow ?? new InvalidOperationException("resolve boom");
            return ResolveResult;
        }
    }

    [Test]
    public void LoaderThrowingArbitraryExceptionDegradesToNotFoundPage()
    {
        var loader = new HostileLoader { ToThrow = new InvalidOperationException("loader says no") };
        UiPage page = null;
        Assert.DoesNotThrow(() => page = UiPage.Load("t.html", loader, new NoImages()));
        Assert.IsNotNull(page);
        Assert.IsNotNull(page.Document.Root);
        Assert.IsTrue(page.Diagnostics.Items.Any(d => d.Code == "LOAD001"));
        Assert.DoesNotThrow(() => page.Update(0.1));
    }

    [Test]
    public void StylesheetThrowingArbitraryExceptionDegrades()
    {
        var inner = new MemoryLoader()
            .Add("t.html", $"<!doctype html><html><head><title>t</title>{Meta}<link rel=stylesheet href='x.css'></head><body><button id=a>A</button></body></html>")
            .Add("x.css", "body{margin:0}");
        var loader = new SelectiveThrowLoader(inner) { ThrowOn = "x.css" };
        UiPage page = null;
        Assert.DoesNotThrow(() => page = UiPage.Load("t.html", loader, new NoImages()));
        Assert.IsNotNull(Get(page, "a"));
        Assert.IsTrue(page.Diagnostics.Items.Any(d => d.Code == "LOAD001" && d.Message.Contains("x.css", StringComparison.Ordinal)));
    }

    private sealed class SelectiveThrowLoader : IResourceLoader
    {
        private readonly MemoryLoader inner;
        public string ThrowOn;
        public SelectiveThrowLoader(MemoryLoader inner) => this.inner = inner;
        public bool TryReadText(string path, [NotNullWhen(true)] out string text)
        {
            if (path != null && path.Contains(ThrowOn, StringComparison.Ordinal)) throw new InvalidOperationException("css boom");
            return inner.TryReadText(path, out text);
        }
        public bool TryReadBytes(string path, [NotNullWhen(true)] out byte[] bytes) => inner.TryReadBytes(path, out bytes);
        public string Resolve(string basePath, string relative) => inner.Resolve(basePath, relative);
    }

    [Test]
    public void LoaderResolveThrowingDegradesDuringLoadAndUpdate()
    {
        var loader = new HostileLoader { ToThrow = new InvalidOperationException("resolve boom"), ThrowOnResolve = true };
        // Seed a page through a good loader first to shape: hostile loader must not break Load of a plain page,
        // nor the per-frame resolution of <img src> once the page exists.
        UiPage good = null;
        Assert.DoesNotThrow(() => good = OpenBody("<img src='pic.png'><button id=a>A</button>"));
        var hostile = new HostileLoader { ThrowOnResolve = true, ToThrow = new InvalidOperationException("resolve boom") };
        UiPage page = null;
        Assert.DoesNotThrow(() => page = UiPage.Load("t.html", hostile, new NoImages()));
        Assert.DoesNotThrow(() => page.Update(0));
        Assert.DoesNotThrow(() => page.SetViewport(500, 300));
        Assert.DoesNotThrow(() => page.Update(0.1));
    }

    [Test]
    public void LoaderResolveReturningNullFallsBackToReference()
    {
        var loader = new HostileLoader { ResolveResult = null };
        UiPage page = null;
        Assert.DoesNotThrow(() => page = UiPage.Load("t.html", loader, new NoImages()));
        Assert.DoesNotThrow(() => page.Update(0));
    }

    private sealed class HostileImages : IImageMetrics
    {
        public Exception ToThrow;
        public float W;
        public float H;
        public bool TryGetSize(string url, out float width, out float height)
        {
            if (ToThrow != null) throw ToThrow;
            width = W; height = H;
            return true;
        }
    }

    [Test]
    public void ImageMetricsThrowingArbitraryExceptionDegrades()
    {
        var images = new HostileImages { ToThrow = new InvalidOperationException("metrics boom") };
        var page = OpenBody("<img src='pic.png'><button id=a>A</button>", images: images);
        Assert.DoesNotThrow(() => page.Update(0.1));
        Assert.IsNotNull(Get(page, "a"));
    }

    [TestCase(1e38f)]
    [TestCase(float.MaxValue)]
    [TestCase(3.4e38f)]
    public void ImageMetricsHugeFiniteSizesAreContained(float huge)
    {
        var images = new HostileImages { W = huge, H = huge };
        var page = OpenBody("<img src='pic.png'><button id=a>A</button>", images: images);
        Assert.DoesNotThrow(() => page.Update(0.1));
        var img = page.Document.QuerySelector("img");
        if (img?.GetBox() is { } box)
        {
            Assert.IsTrue(float.IsFinite(box.Width) && float.IsFinite(box.Height), "box must stay finite");
            Assert.LessOrEqual(box.Width, 1e7f + 1f);
            Assert.LessOrEqual(box.Height, 1e7f + 1f);
        }
    }

    [Test]
    public void FontsThrowingArbitraryExceptionDegrade()
    {
        var page = OpenBody("<button id=a>A</button>",
            "@font-face{font-family:X;src:local('X')}",
            fonts: new HostileFonts());
        Assert.IsNotNull(Get(page, "a"));
        Assert.DoesNotThrow(() => page.Update(0.1));
    }

    private sealed class HostileFonts : ILocalFonts
    {
        public bool TryRead(string name, [NotNullWhen(true)] out byte[] bytes) =>
            throw new InvalidOperationException("font boom");
    }

    // ---------------- hostile listeners: throw mid-operation ----------------

    [Test]
    public void ThrowingClickHandlerDoesNotHalfApplyCheckbox()
    {
        var page = OpenBody("<input id=c type=checkbox>");
        var box = Get(page, "c");
        box.AddEventListener("click", _ => throw new InvalidOperationException("handler boom"));
        // A synthetic DispatchEvent never runs the engine's click default (that's ClickActions' job);
        // the pointer path must still toggle the checkbox and the engine must still return cleanly.
        page.Focus(box);
        page.PointerMove(10, 10);
        Assert.DoesNotThrow(() => page.PointerDown(0));
        Assert.DoesNotThrow(() => page.PointerUp(0));
        Assert.IsTrue(box.HasAttribute("checked"), "The click default must still apply when a listener throws.");
        Assert.IsTrue(page.Diagnostics.Items.Any(d => d.Code == "HTML011"));
        Assert.DoesNotThrow(() => page.Update(0.1));
    }

    [Test]
    public void ThrowingInputHandlerDoesNotSwallowChange()
    {
        var page = OpenBody("<input id=t value='old'>");
        var field = Get(page, "t");
        int changes = 0;
        field.AddEventListener("input", _ => throw new InvalidOperationException("input boom"));
        field.AddEventListener("change", _ => changes++);
        page.Focus(field);
        Assert.DoesNotThrow(() => page.TypeText("x"));
        Assert.DoesNotThrow(() => page.Blur());
        Assert.AreEqual(1, changes, "change must fire exactly once even when an input handler throws.");
        Assert.AreEqual("x", field.GetAttribute("value"));
    }

    [Test]
    public void ThrowingFocusHandlerDoesNotDesyncEditing()
    {
        var page = OpenBody("<input id=t value='old'><button id=b>B</button>");
        var field = Get(page, "t");
        int focuses = 0;
        field.AddEventListener("focus", _ => { focuses++; throw new InvalidOperationException("focus boom"); });
        Assert.DoesNotThrow(() => page.Focus(field));
        Assert.AreSame(field, page.FocusedElement);
        Assert.AreSame(field, page.EditedField, "Editing state must follow the actual focus even when a focus handler throws.");
        Assert.DoesNotThrow(() => page.Blur());
        Assert.IsNull(page.EditedField);
    }

    [Test]
    public void ThrowingDragstartHandlerDoesNotLeavePhantomDrag()
    {
        var page = OpenBody("<div id=drag draggable='true' style='position:absolute;left:0;top:0;width:100px;height:40px'>D</div><button id=b>B</button>");
        var drag = Get(page, "drag");
        drag.AddEventListener("dragstart", _ => throw new InvalidOperationException("drag boom"));
        page.Focus(drag);
        Assert.DoesNotThrow(() => page.Grab());
        Assert.IsFalse(page.IsDragging, "A throwing dragstart must not leave a phantom drag behind.");
        Assert.IsNull(page.DraggedElement);
        Assert.DoesNotThrow(() => page.Update(0.1));
    }

    [Test]
    public void ThrowingPointerHandlerDoesNotWedgePress()
    {
        var page = OpenBody("<button id=a>A</button>");
        var a = Get(page, "a");
        int clicks = 0;
        a.AddEventListener("click", _ => { clicks++; throw new InvalidOperationException("click boom"); });
        page.PointerMove(10, 10);
        Assert.DoesNotThrow(() => page.PointerDown(0));
        Assert.DoesNotThrow(() => page.PointerUp(0));
        Assert.DoesNotThrow(() => page.PointerMove(20, 10));
        Assert.DoesNotThrow(() => page.Update(0.1));
        Assert.AreEqual(1, clicks);
    }

    [Test]
    public void ThrowingScrollHandlerDoesNotBreakWheel()
    {
        var page = OpenBody("<div id=s style='position:absolute;left:0;top:100px;width:300px;height:100px;overflow-y:auto'><div style='height:400px'></div></div>");
        var s = Get(page, "s");
        s.AddEventListener("scroll", _ => throw new InvalidOperationException("scroll boom"));
        page.PointerMove(10, 110);
        Assert.DoesNotThrow(() => page.Wheel(0, 50));
        Assert.DoesNotThrow(() => page.Update(0.1));
    }

    [Test]
    public void ThrowingHandlerIsReportedOnceNotEveryFrame()
    {
        var page = OpenBody("<button id=a>A</button>");
        var a = Get(page, "a");
        a.AddEventListener("click", _ => throw new InvalidOperationException("boom"));
        for (int i = 0; i < 4; i++)
        {
            Assert.DoesNotThrow(() => a.DispatchEvent(new UiEvent("click")));
        }
        var reports = page.Diagnostics.Items.Count(d => d.Code == "HTML011");
        Assert.AreEqual(1, reports, "A repeatedly throwing handler is reported once, not once per dispatch.");
    }

    [Test]
    public void SubsequentHandlersStillRunWhenAnEarlierOneThrows()
    {
        var page = OpenBody("<button id=a>A</button>");
        var a = Get(page, "a");
        int second = 0;
        a.AddEventListener("click", _ => throw new InvalidOperationException("first boom"));
        a.AddEventListener("click", _ => second++);
        Assert.DoesNotThrow(() => a.DispatchEvent(new UiEvent("click")));
        Assert.AreEqual(1, second, "One throwing handler must not silence the remaining handlers of the same element.");
        Assert.AreEqual(1, page.Diagnostics.Items.Count(d => d.Code == "HTML011"));
    }

    [Test]
    public void OnClickWithNullActionIsIgnoredNotNreOnClick()
    {
        var page = OpenBody("<button id=a>A</button>");
        var a = Get(page, "a");
        Assert.DoesNotThrow(() => a.OnClick(null));
        Assert.DoesNotThrow(() => a.DispatchEvent(new UiEvent("click")));
        Assert.AreEqual(0, page.Diagnostics.Items.Count(d => d.Code == "HTML011"));
    }

    [Test]
    public void UpdateWithThrowingFocusHandlerDoesNotWedgeFrames()
    {
        var page = OpenBody("<button id=a>A</button><button id=b>B</button>");
        Get(page, "a").AddEventListener("focus", _ => throw new InvalidOperationException("focus boom"));
        Assert.DoesNotThrow(() => page.Focus(Get(page, "a")));
        for (int i = 0; i < 3; i++)
            Assert.DoesNotThrow(() => page.Update(i * 0.1));
        Assert.AreSame(Get(page, "a"), page.FocusedElement);
    }

    // ---------------- malformed elements & overflow attributes ----------------

    [Test]
    public void NegativeMaxlengthDoesNotCorruptEditing()
    {
        var page = OpenBody("<input id=t maxlength='-5' value=''>");
        var field = Get(page, "t");
        page.Focus(field);
        Assert.DoesNotThrow(() => page.TypeText("hello"));
        Assert.AreEqual("hello", field.GetAttribute("value"), "A negative maxlength must be treated as malformed (unlimited), not as a zero-length trap.");
    }

    [Test]
    public void MaxlengthAtIntMaxDoesNotOverflowInsert()
    {
        var page = OpenBody("<input id=t maxlength='2147483647' value='ab'>");
        var field = Get(page, "t");
        page.Focus(field);
        Assert.DoesNotThrow(() => page.TypeText("cd"));
        Assert.AreEqual("cd", field.GetAttribute("value"), "Focusing selects the existing text, so typed text replaces it — and a maxlength of int.MaxValue must not overflow the insert maths and refuse all typing.");
    }

    [Test]
    public void TabindexAtIntExtremesDoesNotBreakTabOrder()
    {
        var page = OpenBody("<button id=a tabindex='2147483647'>A</button><button id=b tabindex='-2147483648'>B</button><button id=c tabindex='1'>C</button>");
        Assert.DoesNotThrow(() => page.MoveFocus());
        Assert.AreEqual("c", page.FocusedElement?.Id, "tabindex 1 comes first even with int.MaxValue present.");
        Assert.DoesNotThrow(() => page.MoveFocus());
        Assert.AreEqual("a", page.FocusedElement?.Id);
        Assert.DoesNotThrow(() => page.MoveFocus());
    }

    [TestCase(-1e308)]
    [TestCase(1e308)]
    public void RangeWithExtremeBoundsStaysFinite(double bound)
    {
        string range = bound < 0 ? $"{bound:R},1e308" : $"-1e308,{bound:R}";
        var page = OpenBody($"<input id=r type=range min='{range.Split(',')[0]}' max='{range.Split(',')[1]}' step='1'>");
        var r = Get(page, "r");
        Assert.DoesNotThrow(() => page.Update(0));
        var rv = RangeValue.Of(r);
        Assert.IsTrue(double.IsFinite(rv.Value), $"Value must stay finite for bounds {range}, got {rv.Value}");
        Assert.IsTrue(double.IsFinite(rv.Fraction), $"Fraction must stay finite for bounds {range}, got {rv.Fraction}");
        Assert.That(rv.Fraction, Is.InRange(0.0, 1.0));
    }

    [Test]
    public void RangeStepSnappingAtHugeStepDoesNotOverflow()
    {
        var page = OpenBody("<input id=r type=range min='0' max='1e308' step='1e308' value='5e307'>");
        var r = Get(page, "r");
        Assert.DoesNotThrow(() => page.Update(0));
        var rv = RangeValue.Of(r);
        Assert.IsTrue(double.IsFinite(rv.Value));
        Assert.IsTrue(rv.Value >= rv.Min && rv.Value <= rv.Max);
    }

    [Test]
    public void NumberFieldWithHugeMinMaxCommitStaysFinite()
    {
        var page = OpenBody("<input id=t type=number min='-1e308' max='1e308'>");
        var field = Get(page, "t");
        page.Focus(field);
        Assert.DoesNotThrow(() => page.TypeText("999999999999999999999999999999"));
        Assert.DoesNotThrow(() => page.Blur());
        string v = field.GetAttribute("value");
        Assert.IsTrue(double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double d) && double.IsFinite(d),
            $"Committed value must be a finite number, got '{v}'");
    }

    [Test]
    public void ImgWidthHeightAttributesHugeAndNegativeAreContained()
    {
        var page = OpenBody("<img id=i src='x.png' width='999999999999999999999' height='-50'><button id=a>A</button>");
        Assert.DoesNotThrow(() => page.Update(0.1));
        var img = Get(page, "i");
        if (img.GetBox() is { } box)
        {
            Assert.IsTrue(float.IsFinite(box.Width) && float.IsFinite(box.Height));
            Assert.GreaterOrEqual(box.Width, 0f);
            Assert.GreaterOrEqual(box.Height, 0f);
        }
    }

    [Test]
    public void GridPlacementWithMaxLineAndSpanDoesNotHangOrCrash()
    {
        string items = string.Concat(Enumerable.Range(0, 40).Select(i =>
            $"<div style='grid-column:1000 / span 1000;grid-row:1000 / span 1000'>x{i}</div>"));
        var page = OpenBody(
            $"<div id=g style='display:grid;grid-template-columns:repeat(1000,10px);grid-template-rows:repeat(1000,10px)'>{items}<button id=a>A</button></div>");
        Assert.DoesNotThrow(() => page.Update(0));
        Assert.DoesNotThrow(() => page.Update(0.1));
        Assert.IsNotNull(Get(page, "a"));
    }

    [Test]
    public void GridPlacementDenseFarItemsDoNotHang()
    {
        string items = string.Concat(Enumerable.Range(0, 30).Select(i =>
            $"<div style='grid-column:500;grid-row:500'>x{i}</div>"));
        var page = OpenBody(
            $"<div id=g style='display:grid;grid-auto-flow:dense;grid-template-columns:repeat(1000,10px);grid-template-rows:repeat(1000,10px)'>{items}<button id=a>A</button></div>");
        Assert.DoesNotThrow(() => page.Update(0));
        Assert.DoesNotThrow(() => page.Update(0.1));
    }

    [Test]
    public void StepsEasingAtIntMaxBoundaryDoesNotInvert()
    {
        var page = OpenBody("<button id=a>A</button>",
            "@keyframes k{from{opacity:0}to{opacity:1}} #a{animation:k 1s steps(2147483647) infinite}");
        Assert.DoesNotThrow(() => page.Update(0));
        Assert.DoesNotThrow(() => page.Update(0.5));
    }

    [Test]
    public void DeepInnerHtmlRoundTripDoesNotOverflowStack()
    {
        var page = OpenBody("<div id=w></div>");
        var w = Get(page, "w");
        string deep = string.Concat(Enumerable.Repeat("<div>", 400)) + "deep" + string.Concat(Enumerable.Repeat("</div>", 400));
        Assert.DoesNotThrow(() => w.InnerHtml = deep);
        Assert.DoesNotThrow(() => _ = w.InnerHtml);
        Assert.DoesNotThrow(() => page.Update(0.1));
        Assert.IsTrue(w.TextContent.Contains("deep", StringComparison.Ordinal));
    }

    [Test]
    public void CloneNodeDeepOnDeepTreeDoesNotOverflow()
    {
        var page = OpenBody("<div id=w></div>");
        var w = Get(page, "w");
        w.InnerHtml = string.Concat(Enumerable.Repeat("<div>", 400)) + "<span id=leaf>x</span>" + string.Concat(Enumerable.Repeat("</div>", 400));
        Element leaf = null;
        Assert.DoesNotThrow(() => leaf = Get(page, "leaf"));
        Assert.IsNotNull(leaf);
        Assert.DoesNotThrow(() => leaf.CloneNode(deep: true));
    }

    [Test]
    public void RasterImageOverflowDimensionsThrowNamedNotWrap()
    {
        Assert.Throws<OverflowException>(() => new RasterImage(100000, 100000));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RasterImage(0, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RasterImage(-5, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RasterImage(10, int.MinValue));
    }

    // ---------------- hostile sizes at the UiPage seam ----------------

    [Test]
    public void SetViewportAtIntMaxDoesNotCrashOrProduceNaNLayout()
    {
        var page = OpenBody("<button id=a>A</button>");
        Assert.DoesNotThrow(() => page.SetViewport(int.MaxValue, int.MaxValue));
        Assert.DoesNotThrow(() => page.Update(0));
        Assert.DoesNotThrow(() => page.Update(0.1));
        var a = Get(page, "a");
        if (a.GetBox() is { } box)
        {
            Assert.IsTrue(float.IsFinite(box.Width) && float.IsFinite(box.Height));
            Assert.IsTrue(float.IsFinite(box.X) && float.IsFinite(box.Y));
        }
        Assert.DoesNotThrow(() => page.SetViewport(int.MinValue, int.MinValue));
        Assert.DoesNotThrow(() => page.Update(0.2));
    }

    [Test]
    public void UpdateWithDecreasingAndNonFiniteTimesDoesNotWedge()
    {
        var page = OpenBody("<button id=a>A</button>");
        Assert.DoesNotThrow(() => page.Update(10));
        Assert.DoesNotThrow(() => page.Update(0));
        Assert.DoesNotThrow(() => page.Update(-1000));
        Assert.DoesNotThrow(() => page.Update(double.NaN));
        Assert.DoesNotThrow(() => page.Update(double.PositiveInfinity));
        Assert.DoesNotThrow(() => page.Update(double.NegativeInfinity));
        Assert.DoesNotThrow(() => page.Update(0.5));
        Assert.AreEqual("a", page.HitTest(10, 10)?.Id);
    }

    [Test]
    public void PointerAtHugeFiniteCoordinatesDoesNotStartPhantomDrag()
    {
        var page = OpenBody("<div id=d draggable='true' style='position:absolute;left:0;top:0;width:100px;height:40px'>D</div>");
        var d = Get(page, "d");
        page.Focus(d);
        Assert.DoesNotThrow(() => page.PointerMove(float.MaxValue, float.MaxValue));
        Assert.DoesNotThrow(() => page.PointerDown(0));
        Assert.DoesNotThrow(() => page.PointerMove(float.MaxValue, float.MaxValue));
        Assert.DoesNotThrow(() => page.PointerUp(0));
        Assert.DoesNotThrow(() => page.Update(0.1));
    }

    // ---------------- hostile list callbacks ----------------

    [Test]
    public void FillThrowingMidRenderLeavesListUsableAfterFix()
    {
        var test = new Lists.ListPage();
        bool fail = true;
        var list = test.Page.AddList("row", test.Container, static (Lists.Player p) => p.Id,
            (row, p) =>
            {
                row.QuerySelector(".name").TextContent = p.Name;
                if (fail && p.Id == 2) throw new InvalidOperationException("fill boom");
            });
        list.Update(Lists.ListPage.Players(1, 2, 3));
        fail = false;
        Assert.DoesNotThrow(() => list.Update(Lists.ListPage.Players(1, 2, 3)));
        test.Update();
        Assert.AreEqual("p1 p2 p3", test.Names, "After the fill stops throwing the list must render cleanly, with no half-built rows left in the container.");
    }

    [Test]
    public void IsUnchangedThrowingLeavesListUsableAfterFix()
    {
        var test = new Lists.ListPage();
        var list = test.Add();
        list.Update(Lists.ListPage.Players(1, 2));
        test.Update();
        list.IsUnchanged = static (_, _) => throw new InvalidOperationException("unchanged boom");
        Assert.DoesNotThrow(() => list.Update(Lists.ListPage.Players(1, 2, 3)), "A throwing IsUnchanged must be reported, not escape Update.");
        Assert.IsTrue(test.Page.Diagnostics.Items.Any(d => d.Code == "HTML011"));
        list.IsUnchanged = null;
        Assert.DoesNotThrow(() => list.Update(Lists.ListPage.Players(1, 2, 3)));
        test.Update();
        Assert.AreEqual("p1 p2 p3", test.Names);
    }

    [Test]
    public void FollowWithThrowingFillDoesNotWedgeEveryFrame()
    {
        var test = new Lists.ListPage();
        bool fail = false;
        var list = test.Page.AddList("row", test.Container, static (Lists.Player p) => p.Id,
            (row, p) =>
            {
                row.QuerySelector(".name").TextContent = p.Name;
                if (fail) throw new InvalidOperationException("fill boom");
            });
        list.Update(Lists.ListPage.Players(1, 2, 3));
        test.Update();
        fail = true;
        Assert.DoesNotThrow(() => test.Update(), "A throwing fill during list follow must not crash Update() and must not wedge every later frame.");
        test.Update();
        fail = false;
        test.Update();
        list.Update(Lists.ListPage.Players(1, 2, 3));
        test.Update();
        Assert.AreEqual("p1 p2 p3", test.Names);
    }

    // ---------------- batch 6: the forgotten seams ----------------

    [Test]
    public void ThrowingChangeHandlerDoesNotLoseDeferredExternalWrite()
    {
        var page = OpenBody("<input id=t value='old'>");
        var field = Get(page, "t");
        field.AddEventListener("change", _ => throw new InvalidOperationException("change boom"));
        page.Focus(field);
        page.TypeText("typed");
        field.SetAttribute("value", "external");
        page.Update(0);
        Assert.DoesNotThrow(() => page.Blur());
        Assert.AreEqual("external", field.GetAttribute("value"),
            "A throwing change handler must not lose the external write deferred during editing.");
    }

    [Test]
    public void RangeStepByAtExtremeBoundsStaysFiniteAndInRange()
    {
        var page = OpenBody("<input id=r type=range min='-1e308' max='1e308' step='1e308' value='0'>");
        var r = Get(page, "r");
        Assert.DoesNotThrow(() => page.Update(0));
        var rv = RangeValue.Of(r);
        Assert.IsTrue(double.IsFinite(rv.Value), $"Value must stay finite, got {rv.Value}");
        Assert.IsTrue(double.IsFinite(rv.Fraction), $"Fraction must stay finite, got {rv.Fraction}");
        Assert.That(rv.Fraction, Is.InRange(0.0, 1.0));
        var stepped = rv.StepBy(3);
        Assert.IsTrue(double.IsFinite(stepped.Value), $"StepBy must stay finite, got {stepped.Value}");
        Assert.IsTrue(stepped.Value >= stepped.Min && stepped.Value <= stepped.Max);
    }

    [Test]
    public void MemoryLoaderRejectsNullKeysAndBytesByName()
    {
        var loader = new MemoryResourceLoader();
        Assert.Throws<ArgumentException>(() => loader.Add(null, "x"));
        Assert.Throws<ArgumentNullException>(() => loader.Add("x", (string)null));
        Assert.Throws<ArgumentNullException>(() => loader.Add("x", (byte[])null));
        Assert.DoesNotThrow(() => loader.TryReadText(null, out _));
        Assert.DoesNotThrow(() => loader.TryReadBytes(null, out _));
        Assert.DoesNotThrow(() => loader.Resolve(null, null));
    }

    [Test]
    public void FolderLoaderWithThrowingWarnStillReadsAndRefusesCleanly()
    {
        string root = Path.Combine(Path.GetTempPath(), "htmlui-warn-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            File.WriteAllText(Path.Combine(root, "ok.html"), "<html></html>");
            var loader = new FolderLoader(root, _ => throw new InvalidOperationException("warn boom"));
            Assert.DoesNotThrow(() => loader.TryReadText("ok.html", out _));
            Assert.DoesNotThrow(() => loader.TryReadText("../escape.txt", out _));
            Assert.IsFalse(loader.TryReadText("../escape.txt", out _));
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    [Test]
    public void GarbageFontBytesThroughLoaderDegradeNotCrash()
    {
        var page = OpenBody("<button id=a>A</button>",
            "@font-face{font-family:X;src:url(bad.ttf)}",
            loader: new MemoryLoader()
                .Add("t.html", $"<!doctype html><html><head><title>t</title>{Meta}<style>@font-face{{font-family:X;src:url(bad.ttf)}}</style></head><body><button id=a>A</button></body></html>")
                .Add("bad.ttf", new byte[] { 0x00, 0x01, 0x00, 0x00, 0xFF, 0xFF, 0xFF, 0xFF }));
        Assert.IsNotNull(Get(page, "a"));
        Assert.IsTrue(page.Diagnostics.Items.Any(d => d.Code == "LOAD002"));
    }

    [Test]
    public void ThrowingKeyboardAndClipboardDoNotAbortEditingPoll()
    {
        var page = UiPage.Load("t.html", new MemoryLoader().Add("t.html", "<!doctype html><title>t</title><input id=\"f\">"), new NoImages());
        page.SetViewport(400, 300);
        page.Update(0);
        var field = page.Document.QuerySelector("#f");
        using var editing = new HtmlUi.Unity.TextEditing(page, new HostileKeyboard(), new HostileClipboard());
        page.Focus(field);
        Assert.DoesNotThrow(() => editing.Poll(1));
        Assert.DoesNotThrow(() => editing.Poll(2));
    }

    private sealed class HostileKeyboard : HtmlUi.Unity.IHtmlUiKeyboard
    {
        public void Start() => throw new InvalidOperationException("start boom");
        public void Halt() => throw new InvalidOperationException("halt boom");
        public HtmlUi.Unity.KeyboardFrame Read() => throw new InvalidOperationException("read boom");
    }

    private sealed class HostileClipboard : HtmlUi.Unity.IHtmlUiClipboard
    {
        public string Text { get => throw new InvalidOperationException("clip get boom"); set => throw new InvalidOperationException("clip set boom"); }
    }
}
