using System;
using System.IO;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;
using HtmlUi.Text;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>What a page does when something about it changes or is broken.</summary>
internal sealed class PageUpkeepTests
{
    /// <summary>Open.</summary>
    private static UiPage Open(string css, string body)
    {
        var page = UiPage.Load("t.html", new MemoryLoader().Add("t.html", $"<!doctype html><title>t</title><meta name=viewport content=\"width=400,height=300\"><style>body {{ margin: 0 }} {css}</style><body>{body}"), new NoImages());
        page.SetViewport(400, 300);
        page.Update(0);
        return page;
    }

    /// <summary>Appearing transform holds fixed boxes.</summary>
    [Test]
    public void AppearingTransformHoldsFixedBoxes()
    {
        var page = Open("#a { margin-left: 100px } .t { transform: translate(0, 0) scale(2) } #b { position: fixed; left: 0; top: 0 }", "<div id=a><div id=b>x</div></div>");
        Assert.AreEqual(-100f, page.Document.GetElementById("b").GetBox().X);
        page.Document.GetElementById("a").ClassList.Add("t");
        page.Update(0);
        Assert.AreEqual(0f, page.Document.GetElementById("b").GetBox().X);
    }

    /// <summary>Endless changes are reported once.</summary>
    [Test]
    public void EndlessChangesAreReportedOnce()
    {
        var page = Open("#a { width: 50px; height: 50px }", "<div id=a></div>");
        var a = page.Document.GetElementById("a");
        int calls = 0;
        a.AddEventListener("pointerenter", _ => a.Hidden = true);
        a.AddEventListener("pointerleave", _ => { calls++; a.Hidden = false; });
        page.PointerMove(5, 5);
        for (int i = 0; i < 4; i++) page.Update(i);
        Assert.Greater(calls, 0);
        Assert.AreEqual(1, page.Diagnostics.Items.Count(d => d.Code == "HTML010"));
    }

    /// <summary>Damaged fonts are reported.</summary>
    [Test]
    public void DamagedFontsAreReported()
    {
        byte[] font = File.ReadAllBytes(TestPaths.Font("RobotoCondensed-Regular.ttf"));
        // The outlines are overwritten; the table of contents stays whole, so the font still loads.
        int glyf = Enumerable.Range(0, font[5]).Select(i => 12 + i * 16).First(at => font.AsSpan(at, 4).SequenceEqual("glyf"u8));
        int start = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(font.AsSpan(glyf + 8)), length = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(font.AsSpan(glyf + 12));
        font.AsSpan(start, length).Fill(0x7f);
        var face = FontFace.Load(font, "broken");
        Assert.IsFalse(face.IsDamaged);
        for (int glyph = 1; glyph < 40; glyph++) face.Outline(glyph);
        Assert.IsTrue(face.IsDamaged);
        var library = new FontLibrary();
        library.Register("a", 400, false, face);
        Assert.AreSame(face, library.DamagedFace);
    }

    /// <summary>Font families are compared without case.</summary>
    [Test]
    public void FontFamiliesAreComparedWithoutCase()
    {
        var library = new FontLibrary();
        library.Register("Arial", 400, false, FontFace.Load(File.ReadAllBytes(TestPaths.Font("RobotoCondensed-Regular.ttf")), "x"));
        Assert.AreSame(library.Match(["Arial"], 400, false), library.Match(["arial"], 400, false));
    }

    /// <summary>Resizing follows media queries and viewport units.</summary>
    [Test]
    public void ResizingFollowsMediaQueriesAndViewportUnits()
    {
        var page = Open("#a { width: 10vw } @media (min-width: 600px) { #a { height: 7px } } #a { opacity: .5 }", "<div id=a></div>");
        foreach (var (width, expected) in new[] { (800, (80f, 7f)), (400, (40f, 0f)), (800, (80f, 7f)) })
        {
            page.SetViewport(width, 300);
            page.Update(0);
            var box = page.Document.GetElementById("a").GetBox();
            Assert.AreEqual(expected, (box.Width, box.Height));
        }
    }

    /// <summary>Ids follow an element to another document.</summary>
    [Test]
    public void IdsFollowAnElementToAnotherDocument()
    {
        var (from, to) = (Open("", "<p id=x><b id=y></b></p>").Document, Open("", "").Document);
        var moved = from.GetElementById("x");
        to.Body.AppendChild(moved);
        Assert.IsNull(from.GetElementById("y"));
        Assert.AreSame(moved.FirstElementChild, to.GetElementById("y"));
        Assert.AreNotEqual(DirtyKind.None, from.Dirty);
    }

    /// <summary>Listeners may remove themselves.</summary>
    [Test]
    public void ListenersMayRemoveThemselves()
    {
        var button = Open("", "<button id=a>a</button>").Document.GetElementById("a");
        string calls = "";
        void Once(UiEvent e) { calls += "1"; button.RemoveEventListener("click", Once); }
        button.AddEventListener("click", Once);
        button.AddEventListener("click", _ => calls += "2");
        button.DispatchEvent(new UiEvent("click"));
        button.DispatchEvent(new UiEvent("click"));
        Assert.AreEqual("122", calls);
    }
}
