using System;
using NUnit.Framework;
using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Tests.Css.Parsing;

/// <summary>Stylesheet parsing: rules, declarations, recovery and at-rules.</summary>
[TestFixture]
public class CssParserTests
{
    /// <summary>Parses CSS text as test.css starting at line 1.</summary>
    private static Stylesheet Parse(string css, DiagnosticBag bag)
    {
        return CssParser.Parse(css, "test.css", 1, bag);
    }

    /// <summary>True when the bag holds a diagnostic with this code.</summary>
    private static bool HasCode(DiagnosticBag bag, string code)
    {
        for (int i = 0; i < bag.Items.Count; i++)
            if (bag.Items[i].Code == code) return true;
        return false;
    }

    /// <summary>First diagnostic with this code, or null.</summary>
    private static Diagnostic Find(DiagnosticBag bag, string code)
    {
        for (int i = 0; i < bag.Items.Count; i++)
            if (bag.Items[i].Code == code) return bag.Items[i];
        return null;
    }

    /// <summary>One rule parses with declarations in source order.</summary>
    [Test]
    public void SingleRule_ParsesDeclarationsInOrder()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("div { color: red; margin: 0px; }", bag);
        Assert.AreEqual(1, sheet.Rules.Count);
        Assert.AreEqual(0, sheet.Rules[0].Order);
        Assert.AreEqual(2, sheet.Rules[0].Declarations.Length);
        Assert.AreEqual("color", sheet.Rules[0].Declarations[0].Property);
        Assert.AreEqual("red", sheet.Rules[0].Declarations[0].Value);
        Assert.AreEqual("margin", sheet.Rules[0].Declarations[1].Property);
        Assert.IsFalse(sheet.Rules[0].Declarations[0].Important);
        Assert.AreEqual(0, bag.Items.Count);
    }

    /// <summary>!important is stripped into the flag, value stays clean.</summary>
    [Test]
    public void Important_IsStrippedIntoFlag()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("p { color: blue !important; }", bag);
        Assert.AreEqual(1, sheet.Rules[0].Declarations.Length);
        Assert.IsTrue(sheet.Rules[0].Declarations[0].Important);
        Assert.AreEqual("blue", sheet.Rules[0].Declarations[0].Value);
    }

    /// <summary>! Important with space and mixed case still counts.</summary>
    [Test]
    public void Important_WithSpaceAndMixedCase()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("p { color: blue ! Important; }", bag);
        Assert.AreEqual(1, sheet.Rules[0].Declarations.Length);
        Assert.IsTrue(sheet.Rules[0].Declarations[0].Important);
        Assert.AreEqual("blue", sheet.Rules[0].Declarations[0].Value);
    }

    /// <summary>Property names lower-case except custom properties keep case.</summary>
    [Test]
    public void PropertyNames_LowercasedExceptCustom()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("div { COLOR: red; --My-Var: 10px; }", bag);
        Assert.AreEqual("color", sheet.Rules[0].Declarations[0].Property);
        Assert.AreEqual("--My-Var", sheet.Rules[0].Declarations[1].Property);
        Assert.AreEqual("10px", sheet.Rules[0].Declarations[1].Value);
    }

    /// <summary>Custom property values keep their raw inner spacing.</summary>
    [Test]
    public void CustomPropertyValue_KeepsRawText()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("div { --x:  a  b  c ; }", bag);
        Assert.AreEqual("a  b  c", sheet.Rules[0].Declarations[0].Value);
    }

    /// <summary>Declaration line/column point at the property name.</summary>
    [Test]
    public void DeclarationLocation_PointsAtPropertyName()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("div {\n  color: red;\n}", bag);
        Assert.AreEqual(2, sheet.Rules[0].Declarations[0].Line);
        Assert.AreEqual(3, sheet.Rules[0].Declarations[0].Column);
    }

    /// <summary>Comments between any tokens are skipped.</summary>
    [Test]
    public void Comments_AreSkippedEverywhere()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("/* head */ div /* mid */ { /* in */ color /* x */ : /* y */ red; } /* tail */", bag);
        Assert.AreEqual(1, sheet.Rules.Count);
        Assert.AreEqual("red", sheet.Rules[0].Declarations[0].Value);
        Assert.AreEqual(0, bag.Items.Count);
    }

    /// <summary>Semicolons and braces inside strings do not end declarations.</summary>
    [Test]
    public void Strings_WithSemicolonsAndBraces_AreKeptIntact()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("div { content: \";}\"; color: red; }", bag);
        Assert.AreEqual(2, sheet.Rules[0].Declarations.Length);
        Assert.AreEqual("\";}\"", sheet.Rules[0].Declarations[0].Value);
        Assert.AreEqual("red", sheet.Rules[0].Declarations[1].Value);
    }

    /// <summary>A declaration without ':' is dropped to the next ';'.</summary>
    [Test]
    public void BadDeclaration_SkipsToNextSemicolon()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("div { color red; margin: 1px; }", bag);
        Assert.AreEqual(1, sheet.Rules[0].Declarations.Length);
        Assert.AreEqual("margin", sheet.Rules[0].Declarations[0].Property);
        Assert.IsTrue(HasCode(bag, "CSS001"));
    }

    /// <summary>A broken trailing declaration keeps the earlier ones.</summary>
    [Test]
    public void BadDeclaration_AtBlockEnd_KeepsEarlierDecls()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("div { color: red; broken }", bag);
        Assert.AreEqual(1, sheet.Rules[0].Declarations.Length);
        Assert.AreEqual("color", sheet.Rules[0].Declarations[0].Property);
        Assert.IsTrue(HasCode(bag, "CSS001"));
    }

    /// <summary>An empty value is a CSS001, not a declaration.</summary>
    [Test]
    public void EmptyValue_IsDiagnosticNotDeclaration()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("div { color:; margin: 2px; }", bag);
        Assert.AreEqual(1, sheet.Rules[0].Declarations.Length);
        Assert.AreEqual("margin", sheet.Rules[0].Declarations[0].Property);
        Assert.IsTrue(HasCode(bag, "CSS001"));
    }

    /// <summary>A bad selector drops only its rule.</summary>
    [Test]
    public void BadSelectorDropsOnlyThatRule()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("div >> span { color: red; } p { color: blue; }", bag);
        Assert.AreEqual(1, sheet.Rules.Count);
        Assert.IsTrue(HasCode(bag, "CSS003"));
    }

    /// <summary>Unknown pseudo-class: CSS003 with the nearest-name hint.</summary>
    [Test]
    public void UnknownPseudoClass_GivesCss003WithNearestHint()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("div:hober { color: red; }", bag);
        Assert.AreEqual(0, sheet.Rules.Count);
        var d = Find(bag, "CSS003");
        Assert.IsNotNull(d);
        StringAssert.Contains("hover", d.Hint);
    }

    /// <summary>A rule without a block is skipped; the sheet recovers.</summary>
    [Test]
    public void MissingBlock_RecoversToNextRule()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("div; p { color: blue; } span { x: 1; }", bag);
        // "div; p" is one invalid prelude (CSS001 at div); only span survives.
        Assert.AreEqual(1, sheet.Rules.Count);
        Assert.IsTrue(HasCode(bag, "CSS001"));
        var d = Find(bag, "CSS001");
        Assert.AreEqual(1, d.Line);
        Assert.AreEqual(1, d.Column);
    }

    /// <summary>A stray top-level '}' is reported and skipped.</summary>
    [Test]
    public void StrayBrace_AtTopLevel_Recovers()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("} div { color: red; }", bag);
        Assert.AreEqual(1, sheet.Rules.Count);
        Assert.IsTrue(HasCode(bag, "CSS001"));
    }

    /// <summary>Rule Order is a running index across the sheet.</summary>
    [Test]
    public void Order_IsRunningIndexAcrossSheet()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("a { x: 1; } b { x: 2; } c { x: 3; }", bag);
        Assert.AreEqual(0, sheet.Rules[0].Order);
        Assert.AreEqual(1, sheet.Rules[1].Order);
        Assert.AreEqual(2, sheet.Rules[2].Order);
    }

    /// <summary>A ';' inside parentheses does not split the value.</summary>
    [Test]
    public void ValueWithParens_IsKeptWhole()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("div { background: url(a;b.png); color: red; }", bag);
        Assert.AreEqual(2, sheet.Rules[0].Declarations.Length);
        Assert.AreEqual("url(a;b.png)", sheet.Rules[0].Declarations[0].Value);
    }

    /// <summary>Embedded styles can start at a later first line.</summary>
    [Test]
    public void FirstLineOffset_ShiftsLines()
    {
        var bag = new DiagnosticBag();
        var sheet = CssParser.Parse("div { color: red; }", "frag.css", 10, bag);
        Assert.AreEqual(10, sheet.Rules[0].Declarations[0].Line);
    }

    /// <summary>from/to/percent frames sort by offset.</summary>
    [Test]
    public void Keyframes_FromToAndPercentages_SortedByOffset()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@keyframes spin { to { opacity: 1; } from { opacity: 0; } 50% { opacity: .5; } }", bag);
        Assert.IsTrue(sheet.Keyframes.ContainsKey("spin"));
        var frames = sheet.Keyframes["spin"].Frames;
        Assert.AreEqual(3, frames.Length);
        Assert.AreEqual(0f, frames[0].Offset);
        Assert.AreEqual(0.5f, frames[1].Offset);
        Assert.AreEqual(1f, frames[2].Offset);
    }

    /// <summary>A comma selector list shares its declarations per offset.</summary>
    [Test]
    public void Keyframes_CommaListSharesDeclarations()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@keyframes pulse { 0%, 100% { opacity: 1; } 50% { opacity: 0; } }", bag);
        var frames = sheet.Keyframes["pulse"].Frames;
        Assert.AreEqual(3, frames.Length);
        Assert.AreEqual("opacity", frames[0].Declarations[0].Property);
        Assert.AreEqual("1", frames[0].Declarations[0].Value);
        Assert.AreEqual("1", frames[2].Declarations[0].Value);
    }

    /// <summary>A bad frame selector skips only that frame.</summary>
    [Test]
    public void Keyframes_BadSelector_IsSkipped()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@keyframes x { middle { opacity: 1; } to { opacity: 0; } }", bag);
        Assert.AreEqual(1, sheet.Keyframes["x"].Frames.Length);
        Assert.AreEqual(1f, sheet.Keyframes["x"].Frames[0].Offset);
        Assert.IsTrue(HasCode(bag, "CSS001"));
    }

    /// <summary>@font-face reads family, weight, style and url/local sources.</summary>
    [Test]
    public void FontFace_UrlAndLocalSources()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@font-face { font-family: \"My Font\"; font-weight: bold; font-style: italic; src: url(fonts/a.woff2) format(\"woff2\"), local(\"My Font\"); }", bag);
        Assert.AreEqual(1, sheet.FontFaces.Count);
        var ff = sheet.FontFaces[0];
        Assert.AreEqual("My Font", ff.Family);
        Assert.AreEqual(700, ff.Weight);
        Assert.IsTrue(ff.Italic);
        Assert.AreEqual(2, ff.Sources.Length);
        Assert.AreEqual("fonts/a.woff2", ff.Sources[0].Url);
        Assert.AreEqual("My Font", ff.Sources[1].Local);
    }

    /// <summary>Numeric weight reads, style defaults to non-italic.</summary>
    [Test]
    public void FontFace_NumericWeightAndDefaults()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@font-face { font-family: Plain; font-weight: 300; src: local(Plain); }", bag);
        Assert.AreEqual(300, sheet.FontFaces[0].Weight);
        Assert.IsFalse(sheet.FontFaces[0].Italic);
        Assert.AreEqual("Plain", sheet.FontFaces[0].Sources[0].Local);
    }

    /// <summary>@font-face without a family is a CSS001 and no rule.</summary>
    [Test]
    public void FontFace_MissingFamily_IsDiagnostic()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@font-face { src: url(x.ttf); }", bag);
        Assert.AreEqual(0, sheet.FontFaces.Count);
        Assert.IsTrue(HasCode(bag, "CSS001"));
    }

    /// <summary>(min-width) matches at the boundary, not below.</summary>
    [Test]
    public void Media_MinWidth_EvaluatesBoundary()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@media (min-width: 600px) { div { color: red; } }", bag);
        var media = sheet.Rules[0].Media;
        Assert.IsNotNull(media);
        Assert.IsTrue(media.Matches(new MediaEnvironment(600, 400)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(599, 400)));
    }

    /// <summary>screen and (max-width) and (min-height) all must hold.</summary>
    [Test]
    public void Media_MaxWidthAndAnd()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@media screen and (max-width: 800px) and (min-height: 300px) { div { color: red; } }", bag);
        var media = sheet.Rules[0].Media;
        Assert.IsTrue(media.Matches(new MediaEnvironment(800, 300)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(801, 300)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(800, 299)));
    }

    /// <summary>Comma-separated queries are an OR.</summary>
    [Test]
    public void Media_CommaIsOr()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@media (min-width: 1000px), (max-height: 200px) { div { color: red; } }", bag);
        var media = sheet.Rules[0].Media;
        Assert.IsTrue(media.Matches(new MediaEnvironment(1200, 900)));
        Assert.IsTrue(media.Matches(new MediaEnvironment(500, 200)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(500, 900)));
    }

    /// <summary>Leading 'not' negates the whole query.</summary>
    [Test]
    public void Media_NotNegates()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@media not (min-width: 600px) { div { color: red; } }", bag);
        var media = sheet.Rules[0].Media;
        Assert.IsFalse(media.Matches(new MediaEnvironment(700, 400)));
        Assert.IsTrue(media.Matches(new MediaEnvironment(500, 400)));
    }

    /// <summary>print never matches on screen; screen and all do.</summary>
    [Test]
    public void Media_PrintNeverMatchesScreenAndAllDo()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@media print { a { x: 1; } } @media screen { b { x: 2; } } @media all { c { x: 3; } }", bag);
        Assert.IsFalse(sheet.Rules[0].Media.Matches(new MediaEnvironment(1000, 1000)));
        Assert.IsTrue(sheet.Rules[1].Media.Matches(new MediaEnvironment(1000, 1000)));
        Assert.IsTrue(sheet.Rules[2].Media.Matches(new MediaEnvironment(1000, 1000)));
    }

    /// <summary>Orientation follows width vs height; square is portrait.</summary>
    [Test]
    public void Media_Orientation()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@media (orientation: landscape) { a { x: 1; } } @media (orientation: portrait) { b { x: 2; } }", bag);
        Assert.IsTrue(sheet.Rules[0].Media.Matches(new MediaEnvironment(1200, 800)));
        Assert.IsFalse(sheet.Rules[0].Media.Matches(new MediaEnvironment(800, 1200)));
        Assert.IsTrue(sheet.Rules[1].Media.Matches(new MediaEnvironment(800, 1200)));
        Assert.IsTrue(sheet.Rules[1].Media.Matches(new MediaEnvironment(800, 800)));
    }

    /// <summary>reduced-motion defaults to false (no-preference).</summary>
    [Test]
    public void Media_PrefersReducedMotion_IsFalse()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@media (prefers-reduced-motion: reduce) { a { x: 1; } } @media (prefers-reduced-motion: no-preference) { b { x: 2; } }", bag);
        Assert.IsFalse(sheet.Rules[0].Media.Matches(new MediaEnvironment(1000, 800)));
        Assert.IsTrue(sheet.Rules[1].Media.Matches(new MediaEnvironment(1000, 800)));
    }

    /// <summary>Exact width/height match only at their values.</summary>
    [Test]
    public void Media_ExactWidthHeight()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@media (width: 800px) and (height: 600px) { a { x: 1; } }", bag);
        var media = sheet.Rules[0].Media;
        Assert.IsTrue(media.Matches(new MediaEnvironment(800, 600)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(801, 600)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(800, 601)));
    }

    /// <summary>Nested @media conditions combine with AND.</summary>
    [Test]
    public void Media_NestedCombinesWithAnd()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@media (min-width: 500px) { @media (max-width: 900px) { div { color: red; } } }", bag);
        Assert.AreEqual(1, sheet.Rules.Count);
        var media = sheet.Rules[0].Media;
        Assert.IsTrue(media.Matches(new MediaEnvironment(700, 400)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(400, 400)));
        Assert.IsFalse(media.Matches(new MediaEnvironment(1000, 400)));
    }

    /// <summary>@import is CSS004 pointing at &lt;link&gt;; following rules still parse.</summary>
    [Test]
    public void Import_WarnsCss004WithLinkHint()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@import url(\"other.css\"); div { color: red; }", bag);
        var d = Find(bag, "CSS004");
        Assert.IsNotNull(d);
        StringAssert.Contains("<link>", d.Hint);
        Assert.AreEqual(1, sheet.Rules.Count);
    }

    /// <summary>@charset is accepted silently.</summary>
    [Test]
    public void Charset_IsIgnoredSilently()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@charset \"utf-8\"; div { color: red; }", bag);
        Assert.AreEqual(1, sheet.Rules.Count);
        Assert.AreEqual(0, bag.Items.Count);
    }

    /// <summary>Unsupported at-rules warn CSS004, unknown ones CSS002; both skip their block.</summary>
    [Test]
    public void UnknownAtRule_GivesCss002AndSkipsBlock()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@supports (display: grid) { div { color: red; } } p { color: blue; }", bag);
        Assert.IsTrue(HasCode(bag, "CSS004"));
        Assert.AreEqual(1, sheet.Rules.Count);
        var bag2 = new DiagnosticBag();
        var sheet2 = Parse("@frobnicate x { a { b: 1; } } p { color: blue; }", bag2);
        Assert.IsTrue(HasCode(bag2, "CSS002"));
        Assert.AreEqual(1, sheet2.Rules.Count);
    }

    /// <summary>A broken @media prelude never matches but parsing recovers.</summary>
    [Test]
    public void BadMedia_PreludeRecovers()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("@media (min-width) { div { color: red; } } p { color: blue; }", bag);
        Assert.AreEqual(2, sheet.Rules.Count);
        Assert.IsFalse(sheet.Rules[0].Media.Matches(new MediaEnvironment(1000, 800)));
        Assert.IsTrue(HasCode(bag, "CSS001"));
    }

    /// <summary>Null and empty input parse to an empty sheet.</summary>
    [Test]
    public void NullAndEmptyInput_NeverThrow()
    {
        var bag = new DiagnosticBag();
        Assert.IsNotNull(CssParser.Parse(null, null, 1, bag));
        Assert.IsNotNull(CssParser.Parse("", "", 1, bag));
        Assert.AreEqual(0, CssParser.Parse("", "", 1, bag).Rules.Count);
    }

    /// <summary>An unclosed block still yields its parsed declarations.</summary>
    [Test]
    public void UnclosedBlock_StillYieldsParsedDecls()
    {
        var bag = new DiagnosticBag();
        var sheet = Parse("div { color: red;", bag);
        Assert.AreEqual(1, sheet.Rules.Count);
        Assert.AreEqual("red", sheet.Rules[0].Declarations[0].Value);
    }

    /// <summary>Recovery diagnostics carry the exact line/column.</summary>
    [Test]
    public void Recovery_ExactLineAndColumn()
    {
        var bag = new DiagnosticBag();
        Parse("div {\n  color red;\n}\n", bag);
        var d = Find(bag, "CSS001");
        Assert.IsNotNull(d);
        Assert.AreEqual(2, d.Line);
        Assert.AreEqual(3, d.Column);
    }

    /// <summary>An unterminated comment is reported at its start line.</summary>
    [TestCase("a { color: red }\n/* note", 2)]
    [TestCase("a { color: red }\n/*/", 2)]
    [TestCase("a { color: red }\n/* note */", 0)]
    public void ACommentThatNeverEndsIsReported(string css, int line)
    {
        var bag = new DiagnosticBag();
        CssParser.Parse(css, "t.css", 1, bag);
        Assert.AreEqual(line, bag.Items.Count == 0 ? 0 : bag.Items[0].Line);
    }
}
