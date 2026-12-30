#nullable disable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>
/// Batch 3 violence: seeded random operation sequences (property-based in spirit — same seed, same
/// sequence, replayable) plus boundary sweeps. The properties asserted are invariants a page must
/// never violate no matter what a confused or malicious caller does: focus/edit/drag/modal are null
/// or attached to live elements, the tree never cycles, pages come to rest once the caller stops,
/// and no operation escapes as an unnamed exception or a hang.
/// </summary>
internal sealed class AdversarialFuzzTests
{
    private const string Css = "body { margin: 0 } button, input, select { position: absolute; left: 0; width: 120px; height: 24px; border: 0; padding: 0; margin: 0 }"
        + " #b { left: 200px } #c { left: 400px } .box { position: absolute; left: 0; top: 100px; width: 300px; height: 100px; overflow-y: auto }"
        + " dialog { position: absolute; left: 0; top: 250px; width: 300px; margin: 0; padding: 0; border: 0 }";

    private const string Body = "<button id=a draggable='true'>A</button><button id=b>B</button>"
        + "<input id=t value=hi><input id=n type=number min=-10 max=100 value=3>"
        + "<input id=r type=range min=0 max=100 value=10><input id=cb type=checkbox><input id=rd type=radio name=g>"
        + "<select id=s><option value=x>X</option><option value=y>Y</option></select>"
        + "<div id=sc class=box><div style='height:400px'></div></div>"
        + "<div id=wrap><span id=plain>text</span></div>"
        + "<dialog id=d><button id=in>In</button><input id=di value=d></dialog>";

    private static UiPage Open(string body = Body, string css = "")
    {
        var loader = new MemoryLoader().Add("t.html", $"<!doctype html><html><head><title>t</title><meta name=viewport content='width=1000,height=600'><style>{Css}{css}</style></head><body>{body}</body></html>");
        var page = UiPage.Load("t.html", loader, new NoImages());
        page.SetViewport(1000, 600);
        page.Update(0);
        return page;
    }

    private static Element Get(UiPage page, string id) => page.Document.GetElementById(id);

    private static readonly string[] HostileValues =
    [
        "", " ", "0", "-1", "99999999999999999999999", "NaN", "Infinity", "-Infinity", "1e999", "abc",
        "<script>alert(1)</script>", "a,b,c", "--x", "var(--x)", "calc(1/0)", "url(javascript:x)",
        new string('x', 500), "5.", ".5", "--1.2.3", "١٢٣", "\0control", "line\nbreak", "\"quote\"", "'q'",
    ];

    private static readonly float[] HostileFloats =
        [float.NaN, float.PositiveInfinity, float.NegativeInfinity, float.MinValue, float.MaxValue, -1f, 0f, 0.001f, 1f, 50f, 1000f, 1e6f];

    private static readonly double[] HostileTimes = [double.NaN, double.PositiveInfinity, double.NegativeInfinity, -1000.0, 0.0, 1e308, -1e308];

    /// <summary>Named, expected throws from hostile-but-API-contracted calls. Anything else is a failure.</summary>
    private static bool IsNamedHostileThrow(Exception ex)
        => ex is InvalidOperationException or ArgumentException or KeyNotFoundException or FormatException;

    /// <summary>The invariants every quiescent page must satisfy after an Update.</summary>
    private static void AssertPageConsistent(UiPage page, string where)
    {
        var focused = page.FocusedElement;
        if (focused != null)
            Assert.IsTrue(focused.IsAttachedToDocument, $"{where}: focused element '{focused.Id}' is not attached");
        var edited = page.EditedField;
        if (edited != null)
            Assert.IsTrue(edited.IsAttachedToDocument, $"{where}: edited field '{edited.Id}' is not attached");
        var dragged = page.DraggedElement;
        if (dragged != null)
            Assert.IsTrue(dragged.IsAttachedToDocument, $"{where}: dragged element '{dragged.Id}' is not attached");
        var modal = page.ModalRoot;
        if (modal != null)
        {
            Assert.IsTrue(modal.IsAttachedToDocument, $"{where}: modal dialog is not attached");
            Assert.IsTrue(modal.HasAttribute("open"), $"{where}: modal dialog is not open");
        }

        var elements = page.Document.Elements.ToList();
        foreach (var el in elements)
        {
            int steps = 0;
            for (Element p = el; p != null; p = p.ParentElement)
            {
                Assert.Less(++steps, elements.Count + 5, $"{where}: parent chain of '{el.Id}' cycles or never ends");
            }
        }
        foreach (string id in elements.Select(static e => e.Id).Where(static i => i.Length > 0).Distinct().Take(8))
        {
            var found = page.Document.GetElementById(id);
            Assert.IsNotNull(found, $"{where}: id '{id}' vanished from the index");
            Assert.AreEqual(id, found!.Id, $"{where}: id index returned the wrong element for '{id}'");
        }
    }

    [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)]
    public void RandomOperationSequencesNeverBreakInvariants(int seed)
    {
        var page = Open();
        var rnd = new SeededRandom(seed);
        var detached = new List<Element>();
        var handlers = new List<(Element El, string Type, Action<UiEvent> Handler)>();

        Element RandomElement()
        {
            var all = page.Document.Elements.ToList();
            return all[rnd.Next(all.Count)];
        }

        void Hook(Element el, string type, Action<UiEvent> handler)
        {
            el.AddEventListener(type, handler);
            handlers.Add((el, type, handler));
        }

        // Hostile handlers: every event surface calls back into the page.
        foreach (var b in page.Document.Elements.Where(static e => e.TagName == "button").ToList())
        {
            var target = b;
            Hook(target, "click", _ =>
            {
                switch (rnd.Next(7))
                {
                    case 0: page.Submit(); break;
                    case 1: page.Focus(RandomElement()); break;
                    case 2: page.Blur(); break;
                    case 3: page.TypeText("!"); break;
                    case 4: page.Navigate(NavDirection.Right); break;
                    case 5: target.SetAttribute("data-x", rnd.Next(int.MaxValue).ToString(CultureInfo.InvariantCulture)); break;
                    default: page.Update(rnd.NextDouble() * 10); break;
                }
            });
            Hook(target, "pointerenter", _ => { if (rnd.Next(3) == 0) target.Hidden = !target.Hidden; });
        }
        foreach (var input in page.Document.Elements.Where(static e => e.TagName == "input").ToList())
        {
            var f = input;
            Hook(f, "input", _ => f.SetAttribute("value", HostileValues[rnd.Next(HostileValues.Length)]));
            Hook(f, "change", _ =>
            {
                foreach (var other in page.Document.Elements.Where(static e => e.TagName == "input"))
                    other.SetAttribute("value", "5");
            });
        }
        var scroller = Get(page, "sc");
        Hook(scroller, "scroll", _ => { if (scroller.GetBox() is { } box) box.ScrollY = 0f; });

        double time = 0;
        for (int step = 0; step < 400; step++)
        {
            time += 0.016;
            try
            {
                switch (rnd.Next(24))
                {
                    case 0: page.PointerMove(HostileFloats[rnd.Next(HostileFloats.Length)], HostileFloats[rnd.Next(HostileFloats.Length)]); break;
                    case 1: page.PointerDown(rnd.Next(-1, 4)); break;
                    case 2: page.PointerUp(rnd.Next(-1, 4)); break;
                    case 3: page.Wheel(HostileFloats[rnd.Next(HostileFloats.Length)], HostileFloats[rnd.Next(HostileFloats.Length)]); break;
                    case 4: page.Navigate((NavDirection)rnd.Next(4)); break;
                    case 5: page.MoveFocus(rnd.Next(2) == 0); break;
                    case 6: page.Submit(); break;
                    case 7: page.Cancel(); break;
                    case 8: page.Grab(); break;
                    case 9: page.CancelDrag(); break;
                    case 10: page.Blur(); break;
                    case 11: page.Focus(RandomElement()); break;
                    case 12: page.Focus(detached.Count > 0 ? detached[rnd.Next(detached.Count)] : RandomElement()); break;
                    case 13: page.TypeText(HostileValues[rnd.Next(HostileValues.Length)]); break;
                    case 14: page.PressEditKey((EditKey)rnd.Next(7), rnd.Next(2) == 0, rnd.Next(2) == 0); break;
                    case 15: page.Update(HostileTimes[rnd.Next(HostileTimes.Length)]); break;
                    case 16: RandomElement().SetAttribute(HostileValues[rnd.Next(6)], HostileValues[rnd.Next(HostileValues.Length)]); break;
                    case 17: RandomElement().Hidden = rnd.Next(2) == 0; break;
                    case 18:
                        {
                            var el = RandomElement();
                            if (el.TagName is not ("html" or "head" or "body"))
                            {
                                el.Remove();
                                if (!detached.Contains(el)) detached.Add(el);
                            }
                            break;
                        }
                    case 19:
                        if (detached.Count > 0)
                        {
                            var el = detached[rnd.Next(detached.Count)];
                            var parent = RandomElement();
                            if (el.Closest(at => ReferenceEquals(at, parent)) == null) parent.AppendChild(el);
                            detached.RemoveAll(d => !d.IsAttachedToDocument && d.Parent != null);
                        }
                        break;
                    case 20: page.SetViewport(rnd.Next(-50, 2000), rnd.Next(-50, 1200)); break;
                    case 21:
                        {
                            var d = page.Document.Elements.FirstOrDefault(static e => e.TagName == "dialog");
                            if (d != null) { if (rnd.Next(2) == 0) d.SetAttribute("open", ""); else d.RemoveAttribute("open"); }
                            break;
                        }
                    case 22: RandomElement().DispatchEvent(new UiEvent(HostileValues[rnd.Next(4)].Length == 0 ? "click" : HostileValues[rnd.Next(HostileValues.Length)])); break;
                    default: page.PointerLeave(); break;
                }
            }
            catch (Exception ex) when (IsNamedHostileThrow(ex)) { /* hostile API contracts throw named errors */ }

            if (step % 25 == 24)
            {
                page.Update(time);
                AssertPageConsistent(page, $"seed {seed} step {step}");
            }
        }

        page.Update(time);
        AssertPageConsistent(page, $"seed {seed} final");

        // Once the caller stops, the page must come to rest.
        foreach (var (el, type, handler) in handlers) el.RemoveEventListener(type, handler);
        page.Blur();
        page.CancelDrag();
        for (int i = 0; i < 5; i++) page.Update(time += 0.1);
        Assert.IsFalse(page.Update(time += 0.1), $"seed {seed}: page never came to rest after the caller stopped");
        AssertPageConsistent(page, $"seed {seed} rest");
    }

    [Test] public void RandomListUpdatesAlwaysMatchTheItems()
    {
        for (int seed = 1; seed <= 4; seed++)
        {
            var rnd = new SeededRandom(seed * 7919);
            var test = new Lists.ListPage(Lists.ListPage.FieldRow);
            var list = test.Add();
            for (int step = 0; step < 120; step++)
            {
                int count = rnd.Next(0, 12);
                var items = new List<Lists.Player>();
                for (int i = 0; i < count; i++)
                    items.Add(new Lists.Player(rnd.Next(0, 6), "n" + rnd.Next(1000), rnd.Next(4) == 0));
                if (rnd.Next(5) == 0) list.IsUnchanged = static (a, b) => a == b; else list.IsUnchanged = null;
                list.Update(items);
                test.Update();
                Assert.AreEqual(items.Count, list.Count, $"seed {seed} step {step}");
                var rows = test.Rows;
                Assert.AreEqual(items.Count, rows.Count, $"seed {seed} step {step}: visible rows {rows.Count} != items {items.Count}");
                for (int i = 0; i < items.Count; i++)
                {
                    // Fill writes the item name into the field, except while that field is being edited.
                    var field = rows[i].QuerySelector("input");
                    Assert.IsNotNull(field);
                    if (!ReferenceEquals(page_Edited(test), field))
                        Assert.AreEqual(items[i].Name, field!.GetAttribute("value"), $"seed {seed} step {step} row {i}");
                    Assert.IsTrue(list.TryGetItem(rows[i], out var got), $"seed {seed} step {step} row {i} not recognised");
                    Assert.AreEqual(items[i], got);
                }
                if (rnd.Next(4) == 0 && items.Count > 0)
                {
                    list.Focus(items[rnd.Next(items.Count)].Id);
                    test.Page.TypeText(rnd.Next(2) == 0 ? "x" : "yy");
                }
                if (rnd.Next(6) == 0) test.Page.Blur();
            }
        }

        static Element page_Edited(Lists.ListPage t) => t.Page.EditedField;
    }

    [Test] public void FocusedListFieldSurvivesRandomUpdatesOrEndsCleanly()
    {
        var rnd = new SeededRandom(42);
        var test = new Lists.ListPage(Lists.ListPage.FieldRow);
        var list = test.Add();
        list.Update(Lists.ListPage.Players(0, 1, 2, 3, 4));
        test.Update();
        list.Focus(2);
        test.Page.TypeText("hello");
        for (int step = 0; step < 60; step++)
        {
            var items = Lists.ListPage.Players([.. Enumerable.Range(0, 7).Where(_ => rnd.Next(3) > 0)]);
            list.Update(items);
            test.Update();
            var edited = test.Page.EditedField;
            if (edited != null)
            {
                Assert.IsTrue(edited.IsAttachedToDocument, $"step {step}: edited field detached");
                Assert.IsNotNull(edited.GetAttribute("value"));
                test.Page.TypeText("!");
                Assert.IsNotNull(test.Page.EditedField?.GetAttribute("value"));
            }
            if (rnd.Next(3) == 0) test.Page.Blur();
            if (rnd.Next(4) == 0 && items.Count > 0) { list.Focus(items[0].Id); test.Page.TypeText("z"); }
        }
        test.Page.Blur();
        list.Update(Lists.ListPage.Players(2));
        test.Update();
        Assert.AreEqual("p2", list.RowOf(2).QuerySelector("input").GetAttribute("value"));
    }

    [Test] public void MovingFocusedElementToAnotherPageLeavesNoGhost()
    {
        var one = Open("<button id=a>A</button>");
        var two = Open("<div id=wrap></div>");
        var a = Get(one, "a");
        one.Focus(a);
        two.Get("wrap").AppendChild(a);
        one.Update(0);
        two.Update(0);
        Assert.IsNull(one.FocusedElement, "The first page must not keep focus on an element it no longer owns.");
        Assert.AreSame(two.Document, a.OwnerDocument);
        Assert.IsTrue(two.Focus(a));
        Assert.AreSame(a, two.FocusedElement);
    }

    [Test] public void NullHostileCallsThrowNamedOrAreSafe()
    {
        var page = Open();
        var a = Get(page, "a");
        Assert.IsFalse(page.Focus(null!));
        Assert.IsNull(a.GetAttribute(null!));
        Assert.IsFalse(a.HasAttribute(null!));
        Assert.IsFalse(a.ToggleAttribute(null!, true));
        Assert.DoesNotThrow(() => a.SetAttribute(null!, "x"));
        Assert.DoesNotThrow(() => a.RemoveAttribute(null!));
        Assert.Throws<ArgumentNullException>(() => a.AppendChild(null!));
        Assert.Throws<ArgumentNullException>(() => a.RemoveChild(null!));
        Assert.Throws<ArgumentNullException>(() => a.InsertBefore(null!, a.FirstElementChild));
        Assert.DoesNotThrow(() => { a.TextContent = null!; });
        Assert.DoesNotThrow(() => { a.InnerHtml = null!; });
        Assert.DoesNotThrow(() => page.Document.CreateElement(null!));
        page.Update(0);
        AssertPageConsistent(page, "after null-hostile calls");
    }

    [Test] public void ChildrenCannotBeMutatedThroughThePublicView()
    {
        var page = Open();
        var a = Get(page, "a");
        // Children is typed IReadOnlyList but historically backed by the live List<Node>.
        // A weaker model will cast it and corrupt parent/index/id bookkeeping. It must not be possible.
        bool castWorked = a.Children is List<Node>;
        if (a.Children is List<Node> live)
        {
            live.Add(page.Document.CreateElement("div"));
            page.Update(0);
            // If the cast worked, the page is corrupt — this assertion documents the hole.
            Assert.IsNotNull(a.Children, "Children view must stay readable");
        }
        Assert.IsFalse(castWorked, "Public Children must not hand out the mutable backing list.");
        AssertPageConsistent(page, "after Children cast attempt");
    }

    [Test] public void RemovingAncestorOfEditedFieldEndsEditing()
    {
        var page = Open("<div id=wrap><input id=t value=old></div><button id=b>B</button>");
        page.Focus(Get(page, "t"));
        page.TypeText("typed");
        Get(page, "wrap").Remove();
        page.Update(0);
        Assert.IsNull(page.EditedField);
        Assert.IsNull(page.FocusedElement);
        Assert.IsTrue(page.Focus(Get(page, "b")));
    }

    [Test] public void RemovingDialogWhileEditingInsideItEndsEditing()
    {
        var page = Open("<dialog id=d open><input id=t value=old></dialog><button id=b>B</button>");
        page.Focus(Get(page, "t"));
        page.TypeText("typed");
        Get(page, "d").Remove();
        page.Update(0);
        Assert.IsNull(page.EditedField);
        Assert.IsNull(page.ModalRoot);
        Assert.IsTrue(page.Focus(Get(page, "b")));
    }

    [Test] public void RemovingSelectAncestorWhileOpenEndsSafely()
    {
        var page = Open("<div id=wrap><select id=s><option value=a>A</option><option value=b>B</option></select></div><button id=b>B</button>");
        Assert.IsTrue(page.Focus(Get(page, "s")));
        Assert.AreEqual("s", page.FocusedElement.Id);
        Assert.IsTrue(page.Submit());
        page.Update(0);
        Get(page, "wrap").Remove();
        Assert.DoesNotThrow(() => page.Update(0.1));
        Assert.DoesNotThrow(() => page.Navigate(NavDirection.Down));
        Assert.DoesNotThrow(() => page.Cancel());
        page.Focus(Get(page, "b"));
        Assert.AreEqual("b", page.FocusedElement.Id);
    }

    [Test] public void ExhaustiveDialogStateSequencesKeepFocusScoped()
    {
        // State-transition violence: every op sequence of length 4 over dialog ops, fresh page each.
        var ops = new Action<UiPage>[]
        {
            p => { p.Document.GetElementById("d").SetAttribute("open", ""); p.Update(0); },
            p => { p.Document.GetElementById("d").RemoveAttribute("open"); p.Update(0); },
            p => p.Cancel(),
            p => p.Submit(),
            p => p.Navigate(NavDirection.Down),
            p => p.Focus(p.Document.GetElementById("out")),
            p => p.Focus(p.Document.GetElementById("in")),
            p => p.Blur(),
        };
        for (int code = 0; code < 4096; code++)
        {
            var page = Open("<button id=out>O</button><dialog id=d><button id=in>I</button></dialog>");
            int c = code;
            for (int i = 0; i < 4; i++) { ops[c % ops.Length](page); c /= ops.Length; }
            page.Update(0);
            var modal = page.ModalRoot;
            var focused = page.FocusedElement;
            if (modal != null && focused != null)
                Assert.IsTrue(focused.Closest(at => at == modal) != null, $"seq {code}: focus '{focused.Id}' escaped open dialog '{modal.Id}'");
            if (!page.Document.GetElementById("d").HasAttribute("open"))
                Assert.AreNotEqual("in", focused?.Id, $"seq {code}: focus stayed in a closed dialog");
        }
    }

    [Test] public void ExhaustiveSelectStateSequencesKeepValueValid()
    {
        var ops = new Action<UiPage>[]
        {
            p => p.Focus(p.Document.GetElementById("s")),
            p => p.Submit(),
            p => p.Navigate(NavDirection.Down),
            p => p.Navigate(NavDirection.Up),
            p => p.Cancel(),
            p => p.Blur(),
            p => p.Document.GetElementById("s").QuerySelector("option")?.Remove(),
            p => p.Document.GetElementById("s").SetAttribute("disabled", ""),
        };
        for (int code = 0; code < 4096; code++)
        {
            var page = Open("<select id=s><option value=x>X</option><option value=y>Y</option></select>");
            int c = code;
            for (int i = 0; i < 4; i++) { ops[c % ops.Length](page); c /= ops.Length; }
            page.Update(0);
            string value = SelectControl.ValueOf(Get(page, "s"));
            Assert.IsTrue(value is null or "x" or "y", $"seq {code}: select value '{value}' is not an option value");
        }
    }

    [Test] public void BoundaryViewportsAndPointerPositionsAreSafe()
    {
        var page = Open();
        foreach ((int w, int h) in new[] { (0, 0), (1, 1), (1, 600), (1000, 1), (-1, 100), (100, -1), (2, 2), (320, 200) })
        {
            Assert.DoesNotThrow(() =>
            {
                page.SetViewport(w, h);
                page.Update(0);
                page.PointerMove(0, 0);
                page.PointerMove(w, h);
                page.PointerMove(-1, -1);
                _ = page.HitTest(0, 0);
                _ = page.HitTest(w, h);
                page.Navigate(NavDirection.Down);
            }, $"viewport {w}x{h}");
        }
        page.SetViewport(1000, 600);
        Assert.IsTrue(page.Update(0.1));
        page.PointerMove(10, 10);
        Assert.IsNotNull(page.HitTest(10, 10), "Page must hit-test again after hostile viewports.");
    }

    [Test] public void BoundaryFormAttributesAreClampedOrRejected()
    {
        string[] mins = ["", "abc", "NaN", "Infinity", "-Infinity", "100", "-100", "1e999", " 5 "];
        string[] maxs = ["", "abc", "NaN", "Infinity", "-Infinity", "-100", "100", "1e999"];
        string[] steps = ["", "0", "-1", "any", "abc", "NaN", "0.001", "1e999"];
        string[] maxlens = ["", "-1", "0", "1", "abc", "999999999999999999999", "2147483647"];
        var rnd = new SeededRandom(7);
        for (int i = 0; i < 60; i++)
        {
            var page = Open("<input id=t type=number value=5><input id=r type=range value=5>");
            var num = Get(page, "t");
            num.SetAttribute("min", mins[rnd.Next(mins.Length)]);
            num.SetAttribute("max", maxs[rnd.Next(maxs.Length)]);
            num.SetAttribute("step", steps[rnd.Next(steps.Length)]);
            var range = Get(page, "r");
            range.SetAttribute("min", mins[rnd.Next(mins.Length)]);
            range.SetAttribute("max", maxs[rnd.Next(maxs.Length)]);
            range.SetAttribute("step", steps[rnd.Next(steps.Length)]);
            var text = Get(page, "t");
            page.Focus(text);
            page.TypeText("12.5");
            page.Blur();
            string v = num.GetAttribute("value");
            if (!string.IsNullOrEmpty(v))
            {
                Assert.IsTrue(double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed), $"committed value '{v}' does not parse");
                Assert.IsTrue(double.IsFinite(parsed), $"committed value '{v}' is not finite");
                double? lo = FormControls.NumberOf(num, "min");
                double? hi = FormControls.NumberOf(num, "max");
                if (lo is { } l && double.IsFinite(l))
                {
                    double hiNorm = hi is { } h && double.IsFinite(h) ? Math.Max(h, l) : double.MaxValue;
                    Assert.That(parsed, Is.InRange(l, hiNorm), $"value {parsed} outside normalized bounds [{l}, {hiNorm}]");
                }
            }
            page.Update(0);
            AssertPageConsistent(page, $"form boundary {i}");
        }
    }

    [Test] public void HostileStyleValuesDoNotHangOrCrash()
    {
        string[] styles =
        [
            "width: calc(1/0)", "width: var(--x); --x: var(--x)", "width: var(--missing)", "width: 999999999px",
            "transform: scale(1e308)", "transform: rotate(1e308deg)", "opacity: NaN", "z-index: 2147483647",
            "grid-template-columns: repeat(100000, 1fr)", "grid-template-columns: repeat(0, 1fr)",
            "transition-duration: 1e9s", "animation-duration: -5s", "font-size: 0px", "font-size: -10px",
            "margin: -99999px", "left: calc(var(--nope) * 2)", "width: min(1px, 2px); height: max(1px, 2px)",
        ];
        foreach (string style in styles)
        {
            var page = Open(css: $"#a {{ {style} }}");
            Assert.DoesNotThrow(() => page.Update(0), style);
            Assert.DoesNotThrow(() => page.Update(0.1), style);
        }
    }

    [Test] public void HostileInnerHtmlAndPlayerTextAreContained()
    {
        var page = Open("<span id=s>safe</span><button id=b>B</button>");
        var s = Get(page, "s");
        s.InnerHtml = "<script>alert(1)</script><button id=pwn>click</button><img src=x onerror=alert(1)>";
        page.Update(0);
        // InnerHtml is documented to parse markup; pinning that it does, and that nothing runs, is the contract.
        Assert.IsNotNull(page.Document.GetElementById("pwn"));
        s.TextContent = "<script>alert(1)</script><button id=pwn2>click</button>";
        page.Update(0);
        Assert.IsNull(page.Document.GetElementById("pwn2"), "TextContent must never create elements.");
        Assert.AreEqual(0, s.ChildElements.Count(e => e.TagName == "button"));
        Assert.IsTrue(page.Focus(Get(page, "b")));
    }

    [Test] public void DeeplyNestedHostileHtmlIsFlattenedNotOverflowed()
    {
        string body = string.Concat(Enumerable.Repeat("<div>", 5000)) + "<button id=a>A</button>" + string.Concat(Enumerable.Repeat("</div>", 5000));
        var page = Open(body);
        page.Update(0);
        Assert.IsNotNull(page.Document.GetElementById("a"));
        int count = page.Document.Elements.Count();
        Assert.Less(count, 6000);
        Assert.IsTrue(page.Focus(Get(page, "a")));
    }

    [Test] public void HugeTextAndAttributeValuesDoNotCrash()
    {
        var page = Open("<input id=t><span id=s>x</span>");
        var field = Get(page, "t");
        field.SetAttribute("value", new string('x', 20000));
        page.Focus(field);
        Assert.DoesNotThrow(() => page.Update(0));
        Assert.DoesNotThrow(() => page.TypeText("y"));
        Assert.DoesNotThrow(() => page.Blur());
        Get(page, "s").TextContent = new string('z', 20000);
        Assert.DoesNotThrow(() => page.Update(0.1));
    }

    [Test] public void RangeValuePropertiesHoldForRandomBounds()
    {
        var page = Open("<input id=r type=range>");
        var range = Get(page, "r");
        var rnd = new SeededRandom(99);
        for (int i = 0; i < 200; i++)
        {
            double min = rnd.NextDouble() * 200 - 100;
            double max = min + rnd.NextDouble() * 200;
            double step = rnd.NextDouble() * 10;
            double value = rnd.NextDouble() * 400 - 100;
            range.SetAttribute("min", min.ToString(CultureInfo.InvariantCulture));
            range.SetAttribute("max", max.ToString(CultureInfo.InvariantCulture));
            range.SetAttribute("step", step.ToString(CultureInfo.InvariantCulture));
            range.SetAttribute("value", value.ToString(CultureInfo.InvariantCulture));
            var rv = RangeValue.Of(range);
            Assert.IsTrue(double.IsFinite(rv.Value), $"iter {i}: value not finite");
            Assert.That(rv.Value, Is.InRange(rv.Min, rv.Max), $"iter {i}: value outside bounds");
            if (rv.Step > 0)
            {
                double units = (rv.Value - rv.Min) / rv.Step;
                Assert.That(Math.Abs(units - Math.Round(units)), Is.LessThan(1e-6), $"iter {i}: value not stepped");
            }
            Assert.IsTrue(rv.Fraction is >= 0 and <= 1, $"iter {i}: fraction outside [0,1]");
        }
    }
}
