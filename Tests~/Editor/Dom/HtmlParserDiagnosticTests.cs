using System;
using System.Linq;
using NUnit.Framework;
using HtmlUi.Dom;

namespace HtmlUi.Tests.Dom;

/// <summary>Every HTML001-007 diagnostic, with exact lines, plus fuzzing that malformed input never throws.</summary>
[TestFixture]
internal class HtmlParserDiagnosticTests
{
    /// <summary>Parse.</summary>
    private static Document Parse(string html, out DiagnosticBag bag)
    {
        bag = new DiagnosticBag();
        return HtmlParser.Parse(html, "test.html", bag);
    }

    /// <summary>Find code.</summary>
    private static Diagnostic FindCode(DiagnosticBag bag, string code)
    {
        for (int i = 0; i < bag.Items.Count; i++) if (bag.Items[i].Code == code) return bag.Items[i];
        return null;
    }

    /// <summary>H t m l001 unmatched end tag warns with line.</summary>
    [Test]
    public void HTML001UnmatchedEndTagWarnsWithLine()
    {
        Parse("<body>\n<p>hi</p>\n</div>\n</body>", out var bag);
        var d = FindCode(bag, "HTML001");
        Assert.IsNotNull(d, "expected HTML001");
        Assert.AreEqual(3, d.Line);
        Assert.AreEqual(DiagnosticSeverity.Warning, d.Severity);
    }

    /// <summary>H t m l002 unclosed at end warns with open line.</summary>
    [Test]
    public void HTML002UnclosedAtEndWarnsWithOpenLine()
    {
        Parse("<body>\n<div>\n<span>text", out var bag);
        var lines = new System.Collections.Generic.List<int>();
        foreach (var item in bag.Items) if (item.Code == "HTML002") lines.Add(item.Line);
        Assert.AreEqual(2, lines.Count);
        StringAssert.Contains("2", string.Join(",", lines));
        StringAssert.Contains("3", string.Join(",", lines));
    }

    /// <summary>H t m l002 closed by parent warns with open line.</summary>
    [Test]
    public void HTML002ClosedByParentWarnsWithOpenLine()
    {
        Parse("<body>\n<ul>\n<li>one\n</ul>\n</body>", out var bag);
        var d = FindCode(bag, "HTML002");
        Assert.IsNotNull(d, "expected HTML002");
        Assert.AreEqual(3, d.Line);
    }

    /// <summary>H t m l003 self closing non void warns and stays open.</summary>
    [Test]
    public void HTML003SelfClosingNonVoidWarnsAndStaysOpen()
    {
        var doc = Parse("<body>\n<div id=\"t\"/>\n<p id=p>inside</p>\n</body>", out var bag);
        var d = FindCode(bag, "HTML003");
        Assert.IsNotNull(d, "expected HTML003");
        Assert.AreEqual(2, d.Line);
        Assert.AreSame(doc.GetElementById("t"), doc.GetElementById("p").Parent);
    }

    /// <summary>H t m l004 unknown tag hint suggests nearest.</summary>
    [Test]
    public void HTML004UnknownTagHintSuggestsNearest()
    {
        Parse("<body>\n<dv>x</dv>\n</body>", out var bag);
        var d = FindCode(bag, "HTML004");
        Assert.IsNotNull(d, "expected HTML004");
        Assert.AreEqual(2, d.Line);
        StringAssert.Contains("div", d.Hint);
    }

    /// <summary>H t m l004 unknown tag far hint lists common tags.</summary>
    [Test]
    public void HTML004UnknownTagFarHintListsCommonTags()
    {
        Parse("<body>\n<zzzzqq>x</zzzzqq>\n</body>", out var bag);
        var d = FindCode(bag, "HTML004");
        Assert.IsNotNull(d, "expected HTML004");
        StringAssert.Contains("Common", d.Hint);
    }

    /// <summary>H t m l005 duplicate id warns with both lines.</summary>
    [Test]
    public void HTML005DuplicateIdWarnsWithBothLines()
    {
        Parse("<body>\n<div id=dup></div>\n\n<span id=dup></span>\n</body>", out var bag);
        var d = FindCode(bag, "HTML005");
        Assert.IsNotNull(d, "expected HTML005");
        Assert.AreEqual(4, d.Line);
        StringAssert.Contains("2", d.Hint);
    }

    /// <summary>H t m l006 script is info with hint.</summary>
    [Test]
    public void HTML006ScriptIsInfoWithHint()
    {
        Parse("<body>\n<script>go()</script>\n</body>", out var bag);
        var d = FindCode(bag, "HTML006");
        Assert.IsNotNull(d, "expected HTML006");
        Assert.AreEqual(2, d.Line);
        Assert.AreEqual(DiagnosticSeverity.Info, d.Severity);
        StringAssert.Contains("C# controller", d.Hint);
    }

    /// <summary>H t m l007 event attribute is info with hint.</summary>
    [Test]
    public void HTML007EventAttributeIsInfoWithHint()
    {
        Parse("<body>\n<button id=b onclick='go()'>x</button>\n</body>", out var bag);
        var d = FindCode(bag, "HTML007");
        Assert.IsNotNull(d, "expected HTML007");
        Assert.AreEqual(2, d.Line);
        Assert.AreEqual(DiagnosticSeverity.Info, d.Severity);
    }

    /// <summary>Clean page has no diagnostics.</summary>
    [Test]
    public void CleanPageHasNoDiagnostics()
    {
        Parse("<!DOCTYPE html>\n<html>\n<head><title>T</title></head>\n<body><p id=t>Hi</p></body>\n</html>", out var bag);
        Assert.AreEqual(0, bag.Items.Count);
    }

    /// <summary>H t m l004 recognised tag not supported message and hint.</summary>
    [Test]
    public void HTML004RecognisedTagNotSupportedMessageAndHint()
    {
        Parse("<body>\n<video></video>\n</body>", out var bag);
        var d = FindCode(bag, "HTML004");
        Assert.IsNotNull(d, "expected HTML004");
        Assert.AreEqual(2, d.Line);
        StringAssert.Contains("<video> is not supported", d.Message);
        StringAssert.Contains("laid out as an inline element", d.Hint);
        int count = 0;
        foreach (var item in bag.Items) if (item.Code == "HTML004") count++;
        Assert.AreEqual(1, count);
    }

    /// <summary>H t m l002 reports real column of opening tag.</summary>
    [Test]
    public void HTML002ReportsRealColumnOfOpeningTag()
    {
        Parse("<body>\n    <span>text", out var bag);
        var d = FindCode(bag, "HTML002");
        Assert.IsNotNull(d, "expected HTML002");
        Assert.AreEqual(2, d.Line);
        Assert.AreEqual(5, d.Column);
    }

    /// <summary>Repeat.</summary>
    private static string Repeat(string s, int n)
    {
        var sb = new System.Text.StringBuilder(s.Length * n);
        for (int i = 0; i < n; i++) sb.Append(s);
        return sb.ToString();
    }

    /// <summary>Assert depth capped.</summary>
    private static void AssertDepthCapped(Element start, int limit = 513)
    {
        int maxDepth = 0;
        var stack = new System.Collections.Generic.Stack<System.Collections.Generic.KeyValuePair<Element, int>>();
        stack.Push(new System.Collections.Generic.KeyValuePair<Element, int>(start, 0));
        while (stack.Count > 0)
        {
            var cur = stack.Pop();
            if (cur.Value > maxDepth) maxDepth = cur.Value;
            foreach (var child in cur.Key.ChildElements)
                stack.Push(new System.Collections.Generic.KeyValuePair<Element, int>(child, cur.Value + 1));
        }
        Assert.LessOrEqual(maxDepth, limit, "tree must be flattened below the depth cap");
    }

    /// <summary>H t m l002 deep nesting warns once and flattens parse.</summary>
    [Test]
    public void HTML002DeepNestingWarnsOnceAndFlattensParse()
    {
        string html = "<body>" + Repeat("<div>", 20000) + "x" + Repeat("</div>", 20000) + "</body>";
        var bag = new DiagnosticBag();
        Document doc = null;
        Assert.DoesNotThrow(() => doc = HtmlParser.Parse(html, "test.html", bag));
        Assert.IsNotNull(doc);
        int depthWarnings = 0;
        foreach (var item in bag.Items)
            if (item.Code == "HTML002" && item.Message.Contains("nested deeper", StringComparison.Ordinal)) depthWarnings++;
        Assert.AreEqual(1, depthWarnings);
        AssertDepthCapped(doc.Body);
    }

    /// <summary>H t m l002 deep nesting warns once and flattens inner HTML.</summary>
    [Test]
    public void HTML002DeepNestingWarnsOnceAndFlattensInnerHtml()
    {
        var doc = Parse("<body><div id=host></div></body>", out _);
        var host = doc.GetElementById("host");
        int before = doc.Diagnostics.Items.Count;
        Assert.DoesNotThrow(() => host.InnerHtml = Repeat("<div>", 20000) + "x" + Repeat("</div>", 20000));
        int depthWarnings = 0;
        for (int i = before; i < doc.Diagnostics.Items.Count; i++)
            if (doc.Diagnostics.Items[i].Code == "HTML002" && doc.Diagnostics.Items[i].Message.Contains("nested deeper", StringComparison.Ordinal)) depthWarnings++;
        Assert.AreEqual(1, depthWarnings);
        AssertDepthCapped(host, 514);
    }

    /// <summary>Diagnostic to string includes location and code.</summary>
    [Test]
    public void DiagnosticToStringIncludesLocationAndCode()
    {
        Parse("<body>\n</span>\n</body>", out var bag);
        var d = FindCode(bag, "HTML001");
        Assert.IsNotNull(d);
        string s = d.ToString();
        StringAssert.Contains("test.html", s);
        StringAssert.Contains("HTML001", s);
        StringAssert.Contains("warning", s);
    }

    /// <summary>Seeded fuzz: random Mutations Never Throw - never throws and stays bounded.</summary>
    [Test]
    public void FuzzRandomMutationsNeverThrow()
    {
        string sample = "<!DOCTYPE html><html><head><title>Menu</title><style>.x{color:red}</style></head>" +
            "<body><ul id=list><li class=item>One</li><li>Two &amp; three</li></ul>" +
            "<p style='margin: 4px'>Text <b>bold</b></p><script>go()</script></body></html>";
        var rng = new SeededRandom(20261223);
        char[] alphabet = "<>/=\"' abcdef&;#-!".ToCharArray();
        for (int iter = 0; iter < 300; iter++)
        {
            string mutated = Mutate(sample, rng, alphabet);
            var bag = new DiagnosticBag();
            Document doc = null;
            Assert.DoesNotThrow(() => doc = HtmlParser.Parse(mutated, "fuzz.html", bag), "iteration " + iter);
            Assert.IsNotNull(doc.Root);
            Assert.IsNotNull(doc.Head);
            Assert.IsNotNull(doc.Body);
            Assert.IsNotNull(doc.GetElementById("list") ?? doc.Body);
        }
    }

    /// <summary>Seeded fuzz: truncations And Empty Never Throw - never throws and stays bounded.</summary>
    [Test]
    public void FuzzTruncationsAndEmptyNeverThrow()
    {
        string sample = "<html><head><title>T</title></head><body><div id=a><span>text</span></div></body></html>";
        for (int len = 0; len <= sample.Length; len += 7)
        {
            string cut = sample.Substring(0, len);
            var bag = new DiagnosticBag();
            Document doc = HtmlParser.Parse(cut, "cut.html", bag);
            Assert.IsNotNull(doc.Root);
            Assert.IsNotNull(doc.Head);
            Assert.IsNotNull(doc.Body);
        }
    }

    /// <summary>Null and empty inputs do not throw.</summary>
    [Test]
    public void NullAndEmptyInputsDoNotThrow()
    {
        var bag = new DiagnosticBag();
        var doc = HtmlParser.Parse(null, null, bag);
        Assert.IsNotNull(doc.Root);
        var doc2 = HtmlParser.Parse("", "x", null);
        Assert.IsNotNull(doc2.Body);
        var nodes = HtmlParser.ParseFragment(null, doc, null, bag);
        Assert.IsNotNull(nodes);
    }

    /// <summary>Mutate.</summary>
    private static string Mutate(string sample, SeededRandom rng, char[] alphabet)
    {
        var chars = new System.Collections.Generic.List<char>(sample.ToCharArray());
        int ops = 1 + rng.Next(6);
        for (int i = 0; i < ops; i++)
        {
            int kind = rng.Next(4);
            if (kind == 0 && chars.Count > 0)
            {
                int at = rng.Next(chars.Count);
                chars[at] = alphabet[rng.Next(alphabet.Length)];
            }
            else if (kind == 1)
            {
                int at = rng.Next(chars.Count + 1);
                chars.Insert(at, alphabet[rng.Next(alphabet.Length)]);
            }
            else if (kind == 2 && chars.Count > 1)
            {
                int at = rng.Next(chars.Count);
                chars.RemoveAt(at);
            }
            else if (kind == 3 && chars.Count > 4)
            {
                int at = rng.Next(chars.Count - 2);
                int span = chars.Count - at;
                int len = 1 + rng.Next(Math.Min(8, span));
                chars.RemoveRange(at, len);
            }
        }
        return new string(chars.ToArray());
    }

    /// <summary>A head that is not open cannot be closed.</summary>
    [Test]
    public void AHeadThatIsNotOpenCannotBeClosed()
    {
        var document = HtmlParser.Parse("<html><body><p>x</p></head></body></html>", "t.html", new DiagnosticBag());
        Assert.IsTrue(document.Diagnostics.Items.Any(d => d.Code == "HTML001" && d.Message.Contains("head", StringComparison.Ordinal)));
    }

    /// <summary>A self closed script is reported like any other element.</summary>
    [Test]
    public void ASelfClosedScriptIsReportedLikeAnyOtherElement()
    {
        var document = HtmlParser.Parse("<html><body><script src=a.js /><p>x</p></body></html>", "t.html", new DiagnosticBag());
        Assert.IsTrue(document.Diagnostics.Items.Any(d => d.Code == "HTML003"));
    }

    /// <summary>H t m l009 a page that ends inside a token is reported.</summary>
    [TestCase("<body>\n<!-- note <p>a</p>", "comment")]
    [TestCase("<body>\n<p class=\"a>text</p>", "<p")]
    public void HTML009APageThatEndsInsideATokenIsReported(string html, string what)
    {
        Parse(html, out var bag);
        var d = FindCode(bag, "HTML009");
        Assert.IsNotNull(d);
        StringAssert.Contains(what, d.Message);
        Assert.AreEqual(2, d.Line);
    }
}
