using System;
using System.Text;
using NUnit.Framework;
using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Tests.Css.Parsing;

/// <summary>Url rewriting: every url(...) form is resolved, strings are left alone.</summary>
[TestFixture]
internal class UrlRewriterTests
{
    /// <summary>Resolver under test: prefixes every address with R:.</summary>
    private static string Resolve(string address) => "R:" + address;

    /// <summary>Parses with the test resolver wired in.</summary>
    private static Stylesheet Parse(string css)
    {
        return CssParser.Parse(css, "test.css", 1, new DiagnosticBag(), Resolve);
    }

    /// <summary>Value text of one declaration.</summary>
    private static string Value(Stylesheet sheet, int rule, int declaration)
    {
        return sheet.Rules[rule].Declarations[declaration].Value;
    }

    /// <summary>Unquoted address is rewritten.</summary>
    [Test]
    public void UnquotedAddressIsRewritten()
    {
        var sheet = Parse("div { background: url(a.png); }");
        Assert.AreEqual("url(\"R:a.png\")", Value(sheet, 0, 0));
    }

    /// <summary>Single quoted address is rewritten.</summary>
    [Test]
    public void SingleQuotedAddressIsRewritten()
    {
        var sheet = Parse("div { background: url('a.png'); }");
        Assert.AreEqual("url(\"R:a.png\")", Value(sheet, 0, 0));
    }

    /// <summary>Double quoted address is rewritten.</summary>
    [Test]
    public void DoubleQuotedAddressIsRewritten()
    {
        var sheet = Parse("div { background: url(\"a.png\"); }");
        Assert.AreEqual("url(\"R:a.png\")", Value(sheet, 0, 0));
    }

    /// <summary>Spaces inside brackets are trimmed.</summary>
    [Test]
    public void SpacesInsideBracketsAreTrimmed()
    {
        var sheet = Parse("div { background: url(  a.png  ); }");
        Assert.AreEqual("url(\"R:a.png\")", Value(sheet, 0, 0));
        var sheet2 = Parse("div { background: url( \"a.png\" ); }");
        Assert.AreEqual("url(\"R:a.png\")", Value(sheet2, 0, 0));
    }

    /// <summary>Several urls in one value are all rewritten.</summary>
    [Test]
    public void SeveralUrlsInOneValueAreAllRewritten()
    {
        var sheet = Parse("div { background: url(a.png) no-repeat, url(b.png) center; }");
        Assert.AreEqual("url(\"R:a.png\") no-repeat, url(\"R:b.png\") center", Value(sheet, 0, 0));
    }

    /// <summary>Uppercase URL is rewritten.</summary>
    [Test]
    public void UppercaseUrlIsRewritten()
    {
        var sheet = Parse("div { background: URL(a.png); }");
        Assert.AreEqual("url(\"R:a.png\")", Value(sheet, 0, 0));
    }

    /// <summary>URL inside content string stays.</summary>
    [Test]
    public void UrlInsideContentStringStays()
    {
        var sheet = Parse("div { content: \"url(a.png)\"; }");
        Assert.AreEqual("\"url(a.png)\"", Value(sheet, 0, 0));
    }

    /// <summary>Empty address stays empty, so it cannot resolve to the page itself.</summary>
    [Test]
    public void EmptyAddressIsLeftAlone()
    {
        var sheet = Parse("div { background: url(); }");
        Assert.AreEqual("url()", Value(sheet, 0, 0));
        var sheet2 = Parse("div { background: url(  ); }");
        Assert.AreEqual("url(  )", Value(sheet2, 0, 0));
    }

    /// <summary>My URL is not a URL function.</summary>
    [Test]
    public void MyUrlIsNotAUrlFunction()
    {
        var sheet = Parse("div { background: myurl(a.png); }");
        Assert.AreEqual("myurl(a.png)", Value(sheet, 0, 0));
    }

    /// <summary>Escaped quote survives round trip.</summary>
    [Test]
    public void EscapedQuoteSurvivesRoundTrip()
    {
        // Input address is a"b.png; a CSS round trip must keep the quote escaped.
        var sheet = Parse("div { background: url(\"a\\\"b.png\"); }");
        Assert.AreEqual("url(\"R:a\\\"b.png\")", Value(sheet, 0, 0));
        var again = Parse("div { background: " + Value(sheet, 0, 0) + "; }");
        Assert.AreEqual("url(\"R:R:a\\\"b.png\")", Value(again, 0, 0));
    }

    /// <summary>Escaped backslash survives round trip.</summary>
    [Test]
    public void EscapedBackslashSurvivesRoundTrip()
    {
        // Input address is a\b.png (one backslash); the rewritten form escapes it.
        var sheet = Parse("div { background: url(\"a\\\\b.png\"); }");
        Assert.AreEqual("url(\"R:a\\\\b.png\")", Value(sheet, 0, 0));
        var again = Parse("div { background: " + Value(sheet, 0, 0) + "; }");
        Assert.AreEqual("url(\"R:R:a\\\\b.png\")", Value(again, 0, 0));
    }

    /// <summary>Font face source is rewritten.</summary>
    [Test]
    public void FontFaceSourceIsRewritten()
    {
        var sheet = Parse("@font-face { font-family: F; src: url(fonts/f.woff2) format(\"woff2\"), local(\"F\"); }");
        Assert.AreEqual(1, sheet.FontFaces.Count);
        Assert.AreEqual("R:fonts/f.woff2", sheet.FontFaces[0].Sources[0].Path);
        Assert.AreEqual("F", sheet.FontFaces[0].Sources[1].Local);
    }

    /// <summary>Keyframes declarations are rewritten.</summary>
    [Test]
    public void KeyframesDeclarationsAreRewritten()
    {
        var sheet = Parse("@keyframes k { from { background-image: url(a.png); } to { background-image: url(b.png); } }");
        var frames = sheet.Keyframes["k"].Frames;
        Assert.AreEqual(2, frames.Count);
        Assert.AreEqual("url(\"R:a.png\")", frames[0].Declarations[0].Value);
        Assert.AreEqual("url(\"R:b.png\")", frames[1].Declarations[0].Value);
    }

    /// <summary>Declarations inside media are rewritten.</summary>
    [Test]
    public void DeclarationsInsideMediaAreRewritten()
    {
        var sheet = Parse("@media (min-width: 100px) { div { background: url(a.png); } }");
        Assert.AreEqual(1, sheet.Rules.Count);
        Assert.AreEqual("url(\"R:a.png\")", Value(sheet, 0, 0));
    }

    /// <summary>Custom property value is rewritten.</summary>
    [Test]
    public void CustomPropertyValueIsRewritten()
    {
        var sheet = Parse("div { --img: url(a.png); }");
        Assert.AreEqual("url(\"R:a.png\")", Value(sheet, 0, 0));
    }

    /// <summary>Address containing quote is escaped.</summary>
    [Test]
    public void AddressContainingQuoteIsEscaped()
    {
        // The resolved address contains a double quote; it must be escaped in the output.
        var sheet = CssParser.Parse("div { background: url(a.png); }", "test.css", 1, new DiagnosticBag(), a => "R:" + a + "\"x");
        Assert.AreEqual("url(\"R:a.png\\\"x\")", Value(sheet, 0, 0));
    }

    /// <summary>Without resolver nothing changes.</summary>
    [Test]
    public void WithoutResolverNothingChanges()
    {
        var sheet = CssParser.Parse("div { background: url(a.png); }", "test.css", 1, new DiagnosticBag());
        Assert.AreEqual("url(a.png)", Value(sheet, 0, 0));
    }

    /// <summary>Seeded fuzz: never Throws And Always Terminates - never throws and stays bounded.</summary>
    [Test]
    public void SeededFuzzNeverThrowsAndAlwaysTerminates()
    {
        var rng = new SeededRandom(12345);
        string[] fragments = { "url(", "a.png", ")", "\"", "'", "\\", " ", "content", ":", ";", "{", "}", "URL(" };
        for (int i = 0; i < 2000; i++)
        {
            var sb = new StringBuilder("div { background: ");
            int count = rng.Next(1, 20);
            for (int j = 0; j < count; j++) sb.Append(fragments[rng.Next(fragments.Length)]);
            sb.Append("; }");
            var sheet = Parse(sb.ToString());
            Assert.IsNotNull(sheet);
        }
    }

    /// <summary>Many rules complete.</summary>
    [Test]
    public void ManyRulesComplete()
    {
        var sb = new StringBuilder();
        for (int i = 0; i < 5000; i++)
            sb.Append("div { background: url(img").Append(i).Append(".png); }\n");
        var sheet = Parse(sb.ToString());
        Assert.AreEqual(5000, sheet.Rules.Count);
        Assert.AreEqual("url(\"R:img0.png\")", Value(sheet, 0, 0));
        Assert.AreEqual("url(\"R:img4999.png\")", Value(sheet, 4999, 0));
    }

    /// <summary>A function that only ends in URL is left alone.</summary>
    [TestCase("my-url(a.png)")]
    [TestCase("--url(a.png)")]
    public void AFunctionThatOnlyEndsInUrlIsLeftAlone(string value)
        => Assert.AreEqual(value, Value(Parse("div { --x: " + value + "; }"), 0, 0));
}
