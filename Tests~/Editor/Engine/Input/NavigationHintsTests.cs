using System;
using System.Collections.Generic;
using NUnit.Framework;
using HtmlUi.Dom;
using HtmlUi.Engine;

namespace HtmlUi.Tests.Engine;

/// <summary>Explicit directional hints stored as attributes on an element.</summary>
[TestFixture]
internal sealed class NavigationHintsTests
{
    /// <summary>By id.</summary>
    private static Element ById(Document doc, string id) => doc.GetElementById(id);

    // Direction names are ASCII; fold A-Z by hand so the attribute name never depends on the locale (CA1308).
    private static string ToLowerAscii(string value)
    {
        bool hasUpper = false;
        foreach (char c in value)
            if (c >= 'A' && c <= 'Z') { hasUpper = true; break; }
        if (!hasUpper) return value;
        var chars = value.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            if (chars[i] >= 'A' && chars[i] <= 'Z') chars[i] = (char)(chars[i] + ('a' - 'A'));
        return new string(chars);
    }

    /// <summary>Try get right hash id resolves.</summary>
    [Test]
    public void TryGetRightHashIdResolves()
    {
        Document doc = HtmlParser.Parse("""
            <html><body><button id="a" data-nav-right="#b">A</button><button id="b">B</button></body></html>
            """, "t.html", new DiagnosticBag());
        Element a = ById(doc, "a");
        Assert.That(NavigationHints.TryGet(a, NavDirection.Right, out Element target), Is.True);
        Assert.That(target, Is.SameAs(ById(doc, "b")));
    }

    /// <summary>Try get right bare id resolves.</summary>
    [Test]
    public void TryGetRightBareIdResolves()
    {
        Document doc = HtmlParser.Parse("""
            <html><body><button id="a" data-nav-right="b">A</button><button id="b">B</button></body></html>
            """, "t.html", new DiagnosticBag());
        Element a = ById(doc, "a");
        Assert.That(NavigationHints.TryGet(a, NavDirection.Right, out Element target), Is.True);
        Assert.That(target?.Id, Is.EqualTo("b"));
    }

    /// <summary>Try get left resolves left hint only.</summary>
    [Test]
    public void TryGetLeftResolvesLeftHintOnly()
    {
        Document doc = HtmlParser.Parse("""
            <html><body><button id="a" data-nav-left="#l" data-nav-right="#r">A</button><button id="l">L</button><button id="r">R</button></body></html>
            """, "t.html", new DiagnosticBag());
        Element a = ById(doc, "a");
        Assert.That(NavigationHints.TryGet(a, NavDirection.Left, out Element left), Is.True);
        Assert.That(left?.Id, Is.EqualTo("l"));
        Assert.That(NavigationHints.TryGet(a, NavDirection.Right, out Element right), Is.True);
        Assert.That(right?.Id, Is.EqualTo("r"));
        Assert.That(NavigationHints.TryGet(a, NavDirection.Up, out Element up), Is.False);
        Assert.That(up, Is.Null);
    }

    /// <summary>Try get up and down resolve.</summary>
    [Test]
    public void TryGetUpAndDownResolve()
    {
        Document doc = HtmlParser.Parse("""
            <html><body><button id="a" data-nav-up="#u" data-nav-down="#d">A</button><button id="u">U</button><button id="d">D</button></body></html>
            """, "t.html", new DiagnosticBag());
        Element a = ById(doc, "a");
        Assert.That(NavigationHints.TryGet(a, NavDirection.Up, out Element up), Is.True);
        Assert.That(up?.Id, Is.EqualTo("u"));
        Assert.That(NavigationHints.TryGet(a, NavDirection.Down, out Element down), Is.True);
        Assert.That(down?.Id, Is.EqualTo("d"));
    }

    /// <summary>Try get none stops movement.</summary>
    [Test]
    public void TryGetNoneStopsMovement()
    {
        Document doc = HtmlParser.Parse("""
            <html><body><button id="a" data-nav-right="none">A</button><button id="b">B</button></body></html>
            """, "t.html", new DiagnosticBag());
        Element a = ById(doc, "a");
        Assert.That(NavigationHints.TryGet(a, NavDirection.Right, out Element target), Is.True);
        Assert.That(target, Is.Null);
    }

    /// <summary>Try get none is case insensitive and trimmed.</summary>
    [Test]
    public void TryGetNoneIsCaseInsensitiveAndTrimmed()
    {
        Document doc = HtmlParser.Parse("""
            <html><body><button id="a" data-nav-down="  NONE  ">A</button></body></html>
            """, "t.html", new DiagnosticBag());
        Element a = ById(doc, "a");
        Assert.That(NavigationHints.TryGet(a, NavDirection.Down, out Element target), Is.True);
        Assert.That(target, Is.Null);
    }

    /// <summary>Try get missing attribute falls back.</summary>
    [Test]
    public void TryGetMissingAttributeFallsBack()
    {
        Document doc = HtmlParser.Parse("""
            <html><body><button id="a">A</button></body></html>
            """, "t.html", new DiagnosticBag());
        Element a = ById(doc, "a");
        Assert.That(NavigationHints.TryGet(a, NavDirection.Right, out Element target), Is.False);
        Assert.That(target, Is.Null);
    }

    /// <summary>Try get blank attribute falls back.</summary>
    [Test]
    public void TryGetBlankAttributeFallsBack()
    {
        Document doc = HtmlParser.Parse("""
            <html><body><button id="a" data-nav-right="   ">A</button><button id="b">B</button></body></html>
            """, "t.html", new DiagnosticBag());
        Element a = ById(doc, "a");
        Assert.That(NavigationHints.TryGet(a, NavDirection.Right, out Element target), Is.False);
        Assert.That(target, Is.Null);
    }

    /// <summary>Try get unknown id falls back.</summary>
    [Test]
    public void TryGetUnknownIdFallsBack()
    {
        Document doc = HtmlParser.Parse("""
            <html><body><button id="a" data-nav-right="#missing">A</button><button id="b">B</button></body></html>
            """, "t.html", new DiagnosticBag());
        Element a = ById(doc, "a");
        Assert.That(NavigationHints.TryGet(a, NavDirection.Right, out Element target), Is.False);
        Assert.That(target, Is.Null);
    }

    /// <summary>Try get hash only falls back.</summary>
    [Test]
    public void TryGetHashOnlyFallsBack()
    {
        Document doc = HtmlParser.Parse("""
            <html><body><button id="a" data-nav-right="#">A</button></body></html>
            """, "t.html", new DiagnosticBag());
        Element a = ById(doc, "a");
        Assert.That(NavigationHints.TryGet(a, NavDirection.Right, out Element target), Is.False);
        Assert.That(target, Is.Null);
    }

    /// <summary>Try get whitespace around id is trimmed.</summary>
    [Test]
    public void TryGetWhitespaceAroundIdIsTrimmed()
    {
        Document doc = HtmlParser.Parse("""
            <html><body><button id="a" data-nav-right="  #b  ">A</button><button id="b">B</button></body></html>
            """, "t.html", new DiagnosticBag());
        Element a = ById(doc, "a");
        Assert.That(NavigationHints.TryGet(a, NavDirection.Right, out Element target), Is.True);
        Assert.That(target?.Id, Is.EqualTo("b"));
    }

    /// <summary>Try get null element falls back.</summary>
    [Test]
    public void TryGetNullElementFallsBack()
    {
        Assert.That(NavigationHints.TryGet(null, NavDirection.Right, out Element target), Is.False);
        Assert.That(target, Is.Null);
    }

    /// <summary>Try get invalid direction falls back.</summary>
    [Test]
    public void TryGetInvalidDirectionFallsBack()
    {
        Document doc = HtmlParser.Parse("""
            <html><body><button id="a" data-nav-right="#b">A</button><button id="b">B</button></body></html>
            """, "t.html", new DiagnosticBag());
        Element a = ById(doc, "a");
        Assert.That(NavigationHints.TryGet(a, (NavDirection)99, out Element target), Is.False);
        Assert.That(target, Is.Null);
    }

    /// <summary>Try get detached element with unknown id falls back.</summary>
    [Test]
    public void TryGetDetachedElementWithUnknownIdFallsBack()
    {
        var doc = new Document();
        Element a = doc.CreateElement("button");
        a.SetAttribute("data-nav-right", "#b");
        Assert.That(NavigationHints.TryGet(a, NavDirection.Right, out Element target), Is.False);
        Assert.That(target, Is.Null);
    }

    /// <summary>Try get detached element with none still stops.</summary>
    [Test]
    public void TryGetDetachedElementWithNoneStillStops()
    {
        var doc = new Document();
        Element a = doc.CreateElement("button");
        a.SetAttribute("data-nav-left", "none");
        Assert.That(NavigationHints.TryGet(a, NavDirection.Left, out Element target), Is.True);
        Assert.That(target, Is.Null);
    }

    /// <summary>Seeded fuzz: try Get Never Throws And Obeys Contract - never throws and stays bounded.</summary>
    [Test]
    public void TryGetSeededFuzzNeverThrowsAndObeysContract()
    {
        var random = new SeededRandom(8675309);
        string[] values =
        [
            "", " ", "#b", "b", "none", "NONE", "#missing", "  #b ", "#", "##", "#b extra", "B", "none ", " noNe",
        ];
        for (int trial = 0; trial < 300; trial++)
        {
            string value = values[random.Next(values.Length)];
            string escaped = value.Replace("\"", "&quot;", StringComparison.Ordinal);
            Document doc = HtmlParser.Parse(
                $"""
                <html><body><button id="a" data-nav-right="{escaped}" data-nav-down="{escaped}" data-nav-left="{escaped}" data-nav-up="{escaped}">A</button><button id="b">B</button></body></html>
                """, "t.html", new DiagnosticBag());
            Element a = ById(doc, "a");
            Assert.That(a, Is.Not.Null);
            foreach (NavDirection dir in new[] { NavDirection.Left, NavDirection.Right, NavDirection.Up, NavDirection.Down })
            {
                bool handled = NavigationHints.TryGet(a, dir, out Element target);
                if (!handled)
                {
                    Assert.That(target, Is.Null);
                }
                else if (target is null)
                {
                    Assert.That(string.Equals(a.GetAttribute("data-nav-" + ToLowerAscii(dir.ToString()))?.Trim(), "none", StringComparison.OrdinalIgnoreCase), Is.True,
                        $"trial {trial} dir {dir} value '{value}'");
                }
                else
                {
                    Assert.That(target.Id, Is.EqualTo("b"));
                }
            }
        }
    }

    /// <summary>Load test thousands of hinted elements completes.</summary>
    [Test]
    public void LoadTestThousandsOfHintedElementsCompletes()
    {
        var parts = new List<string> { "<html><body>" };
        for (int i = 0; i < 5000; i++)
            parts.Add($"<button id=\"b{i}\" data-nav-right=\"#b{i + 1}\" data-nav-left=\"none\">x</button>");
        parts.Add("<button id=\"b5000\">end</button></body></html>");
        Document doc = HtmlParser.Parse(string.Concat(parts), "t.html", new DiagnosticBag());
        Element first = ById(doc, "b0");
        Assert.That(NavigationHints.TryGet(first, NavDirection.Right, out Element target), Is.True);
        Assert.That(target?.Id, Is.EqualTo("b1"));
        Assert.That(NavigationHints.TryGet(first, NavDirection.Left, out Element left), Is.True);
        Assert.That(left, Is.Null);
        Element last = ById(doc, "b5000");
        Assert.That(NavigationHints.TryGet(last, NavDirection.Right, out Element none), Is.False);
        Assert.That(none, Is.Null);
    }
}
