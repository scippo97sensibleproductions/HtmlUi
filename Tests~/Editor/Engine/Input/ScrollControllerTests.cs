using System;
using NUnit.Framework;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;

namespace HtmlUi.Tests.Engine;

    /// <summary>Hand-built box trees proving wheel hunting, clamping and least-scroll reveal.</summary>
    [TestFixture]
    internal sealed class ScrollControllerTests
    {
        /// <summary>Page.</summary>
        private static Document Page(string html = "<html><body><div id=\"a\">x</div></body></html>")
        {
            return HtmlParser.Parse(html, "t.html", new DiagnosticBag());
        }

        private static LayoutBox Box(
            string html, float x = 0f, float y = 0f, float w = 100f, float h = 100f,
            Overflow overflowX = Overflow.Auto, Overflow overflowY = Overflow.Auto,
            float scrollW = 0f, float scrollH = 0f, float scrollX = 0f, float scrollY = 0f,
            Edges<float> border = default, Element element = null)
        {
            return new LayoutBox
            {
                Element = element,
                Style = new ComputedStyle { OverflowX = overflowX, OverflowY = overflowY },
                X = x, Y = y, Width = w, Height = h,
                Border = border,
                ScrollWidth = scrollW, ScrollHeight = scrollH,
                ScrollX = scrollX, ScrollY = scrollY,
            };
        }

        /// <summary>Child.</summary>
        private static LayoutBox Child(LayoutBox parent, LayoutBox child)
        {
            child.Parent = parent;
            parent.ChildList.Add(child);
            return child;
        }

        /// <summary>Elem.</summary>
        private static Element Elem(Document doc, string id)
        {
            return doc.GetElementById(id);
        }

        /// <summary>Wheel only visible box does not scroll.</summary>
        [Test]
        public void WheelOnlyVisibleBoxDoesNotScroll()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            var box = Box("<div>", overflowX: Overflow.Visible, overflowY: Overflow.Visible, scrollW: 500f, scrollH: 500f);
            Assert.IsFalse(ctl.Wheel(box, 10f, 10f));
            Assert.AreEqual(0f, box.ScrollX);
            Assert.AreEqual(0f, box.ScrollY);
        }

        /// <summary>Wheel hidden box does not scroll with wheel.</summary>
        [Test]
        public void WheelHiddenBoxDoesNotScrollWithWheel()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            var box = Box("<div>", overflowX: Overflow.Hidden, overflowY: Overflow.Hidden, scrollW: 500f, scrollH: 500f);
            Assert.IsFalse(ctl.Wheel(box, 10f, 10f));
            Assert.AreEqual(0f, box.ScrollX);
        }

        /// <summary>Wheel x and y take different amounts.</summary>
        [Test]
        public void WheelXAndYTakeDifferentAmounts()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            // Padding box 100x100, scroll 300x400 => max 200 x 300.
            var box = Box("<div>", scrollW: 300f, scrollH: 400f);
            Assert.IsTrue(ctl.Wheel(box, 30f, 120f));
            Assert.AreEqual(30f, box.ScrollX);
            Assert.AreEqual(120f, box.ScrollY);
        }

        /// <summary>Wheel clamps at both ends both axes.</summary>
        [Test]
        public void WheelClampsAtBothEndsBothAxes()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            var box = Box("<div>", scrollW: 300f, scrollH: 400f, scrollX: 10f, scrollY: 20f);
            // Max X=200, max Y=300.
            Assert.IsTrue(ctl.Wheel(box, 1000f, 1000f));
            Assert.AreEqual(200f, box.ScrollX);
            Assert.AreEqual(300f, box.ScrollY);
            Assert.IsTrue(ctl.Wheel(box, -1000f, -1000f));
            Assert.AreEqual(0f, box.ScrollX);
            Assert.AreEqual(0f, box.ScrollY);
        }

        /// <summary>Wheel hunts up when inner at end.</summary>
        [Test]
        public void WheelHuntsUpWhenInnerAtEnd()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            var outer = Box("<div>", scrollW: 500f, scrollH: 500f);
            var inner = Box("<div>", scrollW: 150f, scrollH: 150f, scrollX: 50f, scrollY: 50f);
            Child(outer, inner);
            // Inner max 50 already at end; whole delta 30 must go to outer.
            Assert.IsTrue(ctl.Wheel(inner, 30f, 40f));
            Assert.AreEqual(50f, inner.ScrollX);
            Assert.AreEqual(50f, inner.ScrollY);
            Assert.AreEqual(30f, outer.ScrollX);
            Assert.AreEqual(40f, outer.ScrollY);
        }

        /// <summary>Wheel inner takes whole delta when it can move.</summary>
        [Test]
        public void WheelInnerTakesWholeDeltaWhenItCanMove()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            var outer = Box("<div>", scrollW: 500f, scrollH: 500f);
            var inner = Box("<div>", scrollW: 500f, scrollH: 500f);
            Child(outer, inner);
            Assert.IsTrue(ctl.Wheel(inner, 25f, 35f));
            Assert.AreEqual(25f, inner.ScrollX);
            Assert.AreEqual(35f, inner.ScrollY);
            Assert.AreEqual(0f, outer.ScrollX);
            Assert.AreEqual(0f, outer.ScrollY);
        }

        /// <summary>Wheel horizontal and vertical taken by different boxes.</summary>
        [Test]
        public void WheelHorizontalAndVerticalTakenByDifferentBoxes()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            var outer = Box("<div>", scrollW: 500f, scrollH: 500f);
            // Inner scrolls Y only.
            var inner = Box("<div>", overflowX: Overflow.Visible, overflowY: Overflow.Auto, scrollW: 500f, scrollH: 500f);
            Child(outer, inner);
            Assert.IsTrue(ctl.Wheel(inner, 15f, 45f));
            Assert.AreEqual(0f, inner.ScrollX);
            Assert.AreEqual(45f, inner.ScrollY);
            Assert.AreEqual(15f, outer.ScrollX);
            Assert.AreEqual(0f, outer.ScrollY);
        }

        /// <summary>Wheel borders shrink range.</summary>
        [Test]
        public void WheelBordersShrinkRange()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            // Width 100 minus borders 10 each side => padding 80; ScrollWidth 280 => max 200.
            // Height 200 minus borders 20+30 => padding 150; ScrollHeight 450 => max 300.
            var borderX = new Edges<float>(Top: 20f, Right: 10f, Bottom: 30f, Left: 10f);
            var box = Box("<div>", w: 100f, h: 200f, border: borderX, scrollW: 280f, scrollH: 450f);
            Assert.IsTrue(ctl.Wheel(box, 1000f, 1000f));
            Assert.AreEqual(200f, box.ScrollX);
            Assert.AreEqual(300f, box.ScrollY);
        }

        /// <summary>Wheel negative moves back.</summary>
        [Test]
        public void WheelNegativeMovesBack()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            var box = Box("<div>", scrollW: 500f, scrollH: 500f, scrollX: 100f, scrollY: 80f);
            Assert.IsTrue(ctl.Wheel(box, -30f, -20f));
            Assert.AreEqual(70f, box.ScrollX);
            Assert.AreEqual(60f, box.ScrollY);
        }

        /// <summary>Wheel null and non finite return false.</summary>
        [Test]
        public void WheelNullAndNonFiniteReturnFalse()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            var box = Box("<div>", scrollW: 500f, scrollH: 500f);
            Assert.IsFalse(ctl.Wheel(null, 10f, 10f));
            Assert.IsFalse(ctl.Wheel(box, float.NaN, 10f));
            Assert.IsFalse(ctl.Wheel(box, 10f, float.NaN));
            Assert.IsFalse(ctl.Wheel(box, float.PositiveInfinity, 10f));
            Assert.IsFalse(ctl.Wheel(box, 10f, float.NegativeInfinity));
            Assert.AreEqual(0f, box.ScrollX);
            Assert.AreEqual(0f, box.ScrollY);
        }

        /// <summary>Wheel huge delta clamps.</summary>
        [Test]
        public void WheelHugeDeltaClamps()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            var box = Box("<div>", scrollW: 300f, scrollH: 400f);
            Assert.IsTrue(ctl.Wheel(box, 1e9f, 1e9f));
            Assert.AreEqual(200f, box.ScrollX);
            Assert.AreEqual(300f, box.ScrollY);
        }

        /// <summary>Wheel no room returns false and stays silent.</summary>
        [Test]
        public void WheelNoRoomReturnsFalseAndStaysSilent()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            var box = Box("<div>", scrollW: 100f, scrollH: 100f);
            var before = doc.Dirty;
            Assert.IsFalse(ctl.Wheel(box, 10f, 10f));
            Assert.AreEqual(before, doc.Dirty);
            Assert.AreEqual(0f, box.ScrollX);
        }

        /// <summary>Wheel fires scroll event and dirties only on change.</summary>
        [Test]
        public void WheelFiresScrollEventAndDirtiesOnlyOnChange()
        {
            var doc = Page("<html><body><div id=\"s\">hello</div></body></html>");
            var ctl = new ScrollController(doc);
            var el = Elem(doc, "s");
            int count = 0;
            string seenType = null;
            bool seenBubbles = true;
            el.AddEventListener("scroll", e => { count++; seenType = e.Type; seenBubbles = e.Bubbles; });
            var box = Box("<div>", element: el, scrollW: 500f, scrollH: 500f);
            doc.ClearDirty();
            Assert.IsTrue(ctl.Wheel(box, 10f, 20f));
            // Both axes scroll the same box, so it announces once per moved axis.
            Assert.AreEqual(2, count);
            Assert.AreEqual("scroll", seenType);
            Assert.IsFalse(seenBubbles);
            Assert.AreEqual(DirtyKind.Paint, doc.Dirty);
            // At max on both axes a further wheel changes nothing.
            Assert.IsTrue(ctl.Wheel(box, 1000f, 1000f));
            count = 0;
            doc.ClearDirty();
            Assert.IsFalse(ctl.Wheel(box, 10f, 10f));
            Assert.AreEqual(0, count);
            Assert.AreEqual(DirtyKind.None, doc.Dirty);
        }

        /// <summary>Scroll into view reveal below moves least.</summary>
        [Test]
        public void ScrollIntoViewRevealBelowMovesLeast()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            // Ancestor padding box 100 tall. Child at y=250 height 40 => span 250..290.
            // Least scroll putting end at 100: 290-100=190.
            var anc = Box("<div>", w: 100f, h: 100f, scrollW: 100f, scrollH: 500f);
            var child = Box("<div>", x: 0f, y: 250f, w: 50f, h: 40f);
            Child(anc, child);
            Assert.IsTrue(ctl.ScrollIntoView(child));
            Assert.AreEqual(190f, anc.ScrollY);
            Assert.AreEqual(0f, anc.ScrollX);
        }

        /// <summary>Scroll into view reveal above moves to start.</summary>
        [Test]
        public void ScrollIntoViewRevealAboveMovesToStart()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            // ScrollY 200 shows 200..300. Child 50..90 is above => scroll to 50.
            var anc = Box("<div>", w: 100f, h: 100f, scrollW: 100f, scrollH: 500f, scrollY: 200f);
            var child = Box("<div>", x: 0f, y: 50f, w: 50f, h: 40f);
            Child(anc, child);
            Assert.IsTrue(ctl.ScrollIntoView(child));
            Assert.AreEqual(50f, anc.ScrollY);
        }

        /// <summary>Scroll into view already visible no change.</summary>
        [Test]
        public void ScrollIntoViewAlreadyVisibleNoChange()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            var anc = Box("<div>", w: 100f, h: 100f, scrollW: 100f, scrollH: 500f, scrollY: 100f);
            var child = Box("<div>", x: 10f, y: 150f, w: 50f, h: 40f);
            Child(anc, child);
            doc.ClearDirty();
            Assert.IsFalse(ctl.ScrollIntoView(child));
            Assert.AreEqual(100f, anc.ScrollY);
            Assert.AreEqual(DirtyKind.None, doc.Dirty);
        }

        /// <summary>Scroll into view larger than view aligns start edge.</summary>
        [Test]
        public void ScrollIntoViewLargerThanViewAlignsStartEdge()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            // View 100 tall. Child y=180 height 250 >= view => align start: scroll 180.
            var anc = Box("<div>", w: 100f, h: 100f, scrollW: 100f, scrollH: 600f);
            var child = Box("<div>", x: 0f, y: 180f, w: 50f, h: 250f);
            Child(anc, child);
            Assert.IsTrue(ctl.ScrollIntoView(child));
            Assert.AreEqual(180f, anc.ScrollY);
        }

        /// <summary>Scroll into view horizontal and vertical differ.</summary>
        [Test]
        public void ScrollIntoViewHorizontalAndVerticalDiffer()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            var anc = Box("<div>", w: 200f, h: 100f, scrollW: 600f, scrollH: 500f);
            var child = Box("<div>", x: 300f, y: 250f, w: 60f, h: 40f);
            Child(anc, child);
            Assert.IsTrue(ctl.ScrollIntoView(child));
            // X: end 360 - view 200 = 160. Y: end 290 - view 100 = 190.
            Assert.AreEqual(160f, anc.ScrollX);
            Assert.AreEqual(190f, anc.ScrollY);
        }

        /// <summary>Scroll into view borders shift origin.</summary>
        [Test]
        public void ScrollIntoViewBordersShiftOrigin()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            // Ancestor border top 30, bottom 10; height 140 => padding view 100.
            // Child Y relative to border box = 300, size 40.
            // Padding span: 300-30=270..310. Least scroll: 310-100=210. Wrong origin (no border)
            // would give 340-100=240, so this catches it.
            var border = new Edges<float>(Top: 30f, Right: 5f, Bottom: 10f, Left: 15f);
            var anc = Box("<div>", w: 120f, h: 140f, border: border, scrollW: 120f, scrollH: 500f);
            var child = Box("<div>", x: 0f, y: 300f, w: 50f, h: 40f);
            Child(anc, child);
            Assert.IsTrue(ctl.ScrollIntoView(child));
            Assert.AreEqual(210f, anc.ScrollY);
            // X: border left 15, width 120 => padding view 100 (120-15-5). Child X 0 size 50:
            // span -15..35 < scroll 0 => clamp to 0, no move.
            Assert.AreEqual(0f, anc.ScrollX);
        }

        /// <summary>Scroll into view nested ancestors both move.</summary>
        [Test]
        public void ScrollIntoViewNestedAncestorsBothMove()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            // Inner 100 tall at Y=500 in outer; target 300 (size 40) inside inner. Inner scrolls
            // to 240, lifting the target to 500 + 60 = 560 in the outer box, whose 100 tall view
            // then needs scroll 500 to show 560..600.
            var outer = Box("<div>", w: 100f, h: 100f, scrollW: 100f, scrollH: 1000f);
            var inner = Box("<div>", x: 0f, y: 500f, w: 100f, h: 100f, scrollW: 100f, scrollH: 500f);
            var target = Box("<div>", x: 0f, y: 300f, w: 50f, h: 40f);
            Child(outer, inner);
            Child(inner, target);
            Assert.IsTrue(ctl.ScrollIntoView(target));
            Assert.AreEqual(240f, inner.ScrollY);
            // Target Y in outer after the inner scroll: 500 + (300 - 240) = 560, size 40,
            // so the outer view of 100 needs scroll 560 + 40 - 100 = 500.
            var expected = 500f + (300f - 240f) + 40f - 100f;
            Assert.AreEqual(expected, outer.ScrollY);
        }

        /// <summary>Scroll into view hidden counts.</summary>
        [Test]
        public void ScrollIntoViewHiddenCounts()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            var anc = Box("<div>", w: 100f, h: 100f, overflowX: Overflow.Hidden, overflowY: Overflow.Hidden, scrollW: 100f, scrollH: 500f);
            var child = Box("<div>", x: 0f, y: 250f, w: 50f, h: 40f);
            Child(anc, child);
            Assert.IsTrue(ctl.ScrollIntoView(child));
            Assert.AreEqual(190f, anc.ScrollY);
        }

        /// <summary>Scroll into view visible skips.</summary>
        [Test]
        public void ScrollIntoViewVisibleSkips()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            var anc = Box("<div>", w: 100f, h: 100f, overflowX: Overflow.Visible, overflowY: Overflow.Visible, scrollW: 100f, scrollH: 500f);
            var child = Box("<div>", x: 0f, y: 250f, w: 50f, h: 40f);
            Child(anc, child);
            Assert.IsFalse(ctl.ScrollIntoView(child));
            Assert.AreEqual(0f, anc.ScrollY);
        }

        /// <summary>Scroll into view clamps to max.</summary>
        [Test]
        public void ScrollIntoViewClampsToMax()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            // Near end: child 470..510 in max scroll 400 (500-100). Least would be 410, clamp 400.
            var anc = Box("<div>", w: 100f, h: 100f, scrollW: 100f, scrollH: 500f);
            var child = Box("<div>", x: 0f, y: 470f, w: 50f, h: 40f);
            Child(anc, child);
            Assert.IsTrue(ctl.ScrollIntoView(child));
            Assert.AreEqual(400f, anc.ScrollY);
        }

        /// <summary>Scroll into view null returns false.</summary>
        [Test]
        public void ScrollIntoViewNullReturnsFalse()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            Assert.IsFalse(ctl.ScrollIntoView(null));
        }

        /// <summary>Scroll into view no change no event no dirty.</summary>
        [Test]
        public void ScrollIntoViewNoChangeNoEventNoDirty()
        {
            var doc = Page("<html><body><div id=\"s\">hello</div></body></html>");
            var ctl = new ScrollController(doc);
            var el = Elem(doc, "s");
            int count = 0;
            el.AddEventListener("scroll", e => count++);
            var anc = Box("<div>", w: 100f, h: 100f, element: el, scrollW: 100f, scrollH: 500f, scrollY: 100f);
            var child = Box("<div>", x: 0f, y: 150f, w: 50f, h: 40f);
            Child(anc, child);
            doc.ClearDirty();
            Assert.IsFalse(ctl.ScrollIntoView(child));
            Assert.AreEqual(0, count);
            Assert.AreEqual(DirtyKind.None, doc.Dirty);
        }

        /// <summary>Scroll into view fires event on change.</summary>
        [Test]
        public void ScrollIntoViewFiresEventOnChange()
        {
            var doc = Page("<html><body><div id=\"s\">hello</div></body></html>");
            var ctl = new ScrollController(doc);
            var el = Elem(doc, "s");
            int count = 0;
            el.AddEventListener("scroll", e => count++);
            var anc = Box("<div>", w: 100f, h: 100f, element: el, scrollW: 100f, scrollH: 500f);
            var child = Box("<div>", x: 0f, y: 250f, w: 50f, h: 40f);
            Child(anc, child);
            doc.ClearDirty();
            Assert.IsTrue(ctl.ScrollIntoView(child));
            Assert.AreEqual(1, count);
            Assert.AreEqual(DirtyKind.Paint, doc.Dirty);
        }

        /// <summary>Scroll into view skips box itself.</summary>
        [Test]
        public void ScrollIntoViewSkipsBoxItself()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            // The box itself is a scroller; only ancestors scroll.
            var box = Box("<div>", w: 100f, h: 100f, scrollW: 500f, scrollH: 500f);
            Assert.IsFalse(ctl.ScrollIntoView(box));
            Assert.AreEqual(0f, box.ScrollX);
            Assert.AreEqual(0f, box.ScrollY);
        }

        /// <summary>Seeded fuzz: wheel And View Stay In Range - never throws and stays bounded.</summary>
        [Test]
        public void SeededFuzzWheelAndViewStayInRange()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            var rng = new SeededRandom(12345);
            for (int i = 0; i < 500; i++)
            {
                float w = 50f + rng.Next(0, 200);
                float h = 50f + rng.Next(0, 200);
                float sw = w + rng.Next(0, 400);
                float sh = h + rng.Next(0, 400);
                var anc = Box("<div>", w: w, h: h, scrollW: sw, scrollH: sh);
                var child = Box("<div>", x: rng.Next(-50, 300), y: rng.Next(-50, 300), w: 10f + rng.Next(0, 300), h: 10f + rng.Next(0, 300));
                Child(anc, child);
                ctl.ScrollIntoView(child);
                Assert.IsFalse(float.IsNaN(anc.ScrollX));
                Assert.IsFalse(float.IsNaN(anc.ScrollY));
                Assert.IsTrue(anc.ScrollX >= 0f && anc.ScrollY >= 0f);
                Assert.IsTrue(anc.ScrollX <= Math.Max(0f, sw - w));
                Assert.IsTrue(anc.ScrollY <= Math.Max(0f, sh - h));
                float dx = rng.Next(-1000, 1000);
                float dy = rng.Next(-1000, 1000);
                ctl.Wheel(child, dx, dy);
                Assert.IsTrue(anc.ScrollX >= 0f && anc.ScrollY >= 0f);
                Assert.IsTrue(anc.ScrollX <= Math.Max(0f, sw - w));
                Assert.IsTrue(anc.ScrollY <= Math.Max(0f, sh - h));
                Assert.IsFalse(float.IsNaN(anc.ScrollX));
                Assert.IsFalse(float.IsNaN(anc.ScrollY));
            }
        }

        /// <summary>Deep chain completes.</summary>
        [Test]
        public void DeepChainCompletes()
        {
            var doc = Page();
            var ctl = new ScrollController(doc);
            LayoutBox root = Box("<div>", scrollW: 300f, scrollH: 300f);
            LayoutBox current = root;
            for (int i = 0; i < 10000; i++)
            {
                var next = Box("<div>", scrollW: 300f, scrollH: 300f);
                Child(current, next);
                current = next;
            }
            Assert.IsTrue(ctl.Wheel(current, 10f, 10f));
            Assert.AreEqual(10f, current.ScrollX);
            Assert.AreEqual(10f, current.ScrollY);
            // The deepest box is already visible in every ancestor: no scroll, no throw.
            Assert.IsFalse(ctl.ScrollIntoView(current));
        }

        /// <summary>Reveal through an inner box that is already scrolled.</summary>
        [Test]
        public void RevealThroughAnInnerBoxThatIsAlreadyScrolled()
        {
            var ctl = new ScrollController(Page());
            var outer = Box("<div>", h: 100f, scrollH: 1000f);
            var inner = Child(outer, Box("<div>", y: 300f, h: 100f, scrollH: 1000f, scrollY: 500f));
            var item = Child(inner, Box("<div>", y: 550f, h: 20f, overflowX: Overflow.Visible, overflowY: Overflow.Visible));
            Assert.IsTrue(ctl.ScrollIntoView(item));
            Assert.AreEqual(500f, inner.ScrollY, "The item is already visible inside the inner box.");
            // It is at 300 + 550 - 500 = 350 in the outer box; 370 - 100 shows its end.
            Assert.AreEqual(270f, outer.ScrollY);
        }
}
