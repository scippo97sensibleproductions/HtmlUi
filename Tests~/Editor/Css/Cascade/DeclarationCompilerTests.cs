using System;
using System.Collections.Generic;
using HtmlUi.Css;
using HtmlUi.Dom;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Cascade;

/// <summary>Declaration checking: names that are wrong, values that are wrong, and order kept.</summary>
internal sealed class DeclarationCompilerTests
{
    /// <summary>Builds a raw declaration with a fixed source location.</summary>
    private static Declaration Decl(string property, string value, bool important = false, string source = "page.css", int line = 3, int column = 7) => new()
    {
        Property = property, Value = value, Important = important, Source = source, Line = line, Column = column,
    };

    /// <summary>Compiles declarations with a fresh diagnostic bag.</summary>
    private static (DiagnosticBag Bag, DeclarationBlock Block) Compile(params Declaration[] declarations)
    {
        var bag = new DiagnosticBag();
        var block = new DeclarationCompiler(bag).Compile(declarations);
        return (bag, block);
    }

    /// <summary>Custom properties pass through trimmed, unchecked, with importance.</summary>
    [Test]
    public void CustomPropertyIsKeptTrimmedAndUnchecked()
    {
        var (bag, block) = Compile(Decl("--Brand-Color", "  1px solid var(--x)  ", important: true));
        Assert.IsEmpty(bag.Items);
        Assert.IsEmpty(block.Properties);
        Assert.AreEqual(1, block.Variables.Length);
        Assert.AreEqual(new CustomProperty("--Brand-Color", "1px solid var(--x)", true), block.Variables[0]);
    }

    /// <summary>Harmless names (incl. prefixed) drop without any diagnostic.</summary>
    [TestCase("will-change")]
    [TestCase("user-select")]
    [TestCase("appearance")]
    [TestCase("-moz-appearance")]
    [TestCase("-ms-user-select")]
    [TestCase("-webkit-font-smoothing")]
    public void IgnoredNamesAreDroppedSilently(string name)
    {
        var (bag, block) = Compile(Decl(name, "none"));
        Assert.IsEmpty(bag.Items, name);
        Assert.IsEmpty(block.Properties, name);
        Assert.IsEmpty(block.Variables, name);
    }

    /// <summary>Unknown property: CSS010 error with the nearest-name hint and exact place.</summary>
    [Test]
    public void UnknownPropertyReportsWithSuggestion()
    {
        var (bag, block) = Compile(Decl("flex-grwo", "1"));
        Assert.IsEmpty(block.Properties);
        Assert.AreEqual(1, bag.Items.Count);
        Diagnostic d = bag.Items[0];
        Assert.AreEqual(DiagnosticSeverity.Error, d.Severity);
        Assert.AreEqual("CSS010", d.Code);
        Assert.AreEqual("unknown property 'flex-grwo'", d.Message);
        Assert.AreEqual("did you mean 'flex-grow'?", d.Hint);
        Assert.AreEqual("page.css", d.Source);
        Assert.AreEqual(3, d.Line);
        Assert.AreEqual(7, d.Column);
    }

    /// <summary>Far-off unknown property: CSS010 with an empty hint.</summary>
    [Test]
    public void UnknownPropertyWithoutSuggestionHasEmptyHint()
    {
        var (bag, block) = Compile(Decl("zzzz", "1", line: 11, column: 2));
        Assert.IsEmpty(block.Properties);
        Assert.AreEqual(1, bag.Items.Count);
        Assert.AreEqual("CSS010", bag.Items[0].Code);
        Assert.AreEqual("unknown property 'zzzz'", bag.Items[0].Message);
        Assert.AreEqual(string.Empty, bag.Items[0].Hint);
        Assert.AreEqual(11, bag.Items[0].Line);
        Assert.AreEqual(2, bag.Items[0].Column);
    }

    /// <summary>Known-but-unsupported properties report their replacement.</summary>
    [TestCase("grid", "use grid-template-columns and grid-template-rows")]
    [TestCase("grid-area", "use grid-column and grid-row")]
    [TestCase("float", "use display: flex")]
    [TestCase("clear", "use display: flex")]
    [TestCase("filter", "use box-shadow, opacity or an image")]
    [TestCase("backdrop-filter", "use box-shadow, opacity or an image")]
    [TestCase("columns", "use display: flex")]
    public void UnsupportedPropertyReportsWithAlternative(string name, string alternative)
    {
        var (bag, block) = Compile(Decl(name, "anything"));
        Assert.IsEmpty(block.Properties, name);
        Assert.AreEqual(1, bag.Items.Count, name);
        Assert.AreEqual("CSS010", bag.Items[0].Code, name);
        Assert.AreEqual($"property '{name}' is not supported", bag.Items[0].Message);
        Assert.AreEqual(alternative, bag.Items[0].Hint);
    }

    /// <summary>inherit/initial/unset (any case, trimmed) are kept as keywords.</summary>
    [TestCase("inherit", "Inherit")]
    [TestCase("INITIAL", "Initial")]
    [TestCase("Unset", "Unset")]
    [TestCase("  inherit  ", "Inherit")]
    public void WideKeywordsAreKeptUnchecked(string value, string keyword)
    {
        var (bag, block) = Compile(Decl("flex-direction", value));
        Assert.IsEmpty(bag.Items, value);
        Assert.AreEqual(1, block.Properties.Length);
        Assert.AreEqual(keyword, block.Properties[0].Keyword.ToString());
        Assert.IsFalse(block.Properties[0].HasVariables);
        Assert.AreEqual("flex-direction", block.Properties[0].Property.Name);
    }

    /// <summary>Values containing var() are kept unchecked for per-element resolution.</summary>
    [Test]
    public void VariableValuesAreKeptUnchecked()
    {
        var (bag, block) = Compile(Decl("flex-grow", "var(--grow, 1)"), Decl("gap", "VAR(--gap)"));
        Assert.IsEmpty(bag.Items);
        Assert.AreEqual(2, block.Properties.Length);
        Assert.IsTrue(block.Properties[0].HasVariables);
        Assert.IsTrue(block.Properties[1].HasVariables);
        Assert.AreEqual("None", block.Properties[0].Keyword.ToString());
    }

    /// <summary>A valid value compiles cleanly.</summary>
    [Test]
    public void ValidValueIsKept()
    {
        var (bag, block) = Compile(Decl("flex-direction", "column"));
        Assert.IsEmpty(bag.Items);
        Assert.AreEqual(1, block.Properties.Length);
        Assert.AreEqual("column", block.Properties[0].Value);
        Assert.IsFalse(block.Properties[0].HasVariables);
        Assert.AreEqual("None", block.Properties[0].Keyword.ToString());
    }

    /// <summary>Invalid value: CSS011 with syntax and an example hint.</summary>
    [Test]
    public void InvalidValueReportsSyntaxAndExample()
    {
        var (bag, block) = Compile(Decl("flex-direction", "12", line: 5, column: 9));
        Assert.IsEmpty(block.Properties);
        Assert.AreEqual(1, bag.Items.Count);
        Diagnostic d = bag.Items[0];
        Assert.AreEqual(DiagnosticSeverity.Error, d.Severity);
        Assert.AreEqual("CSS011", d.Code);
        Assert.AreEqual("invalid value '12' for 'flex-direction'", d.Message);
        Assert.AreEqual("use row | row-reverse | column | column-reverse, for example flex-direction: column", d.Hint);
        Assert.AreEqual(5, d.Line);
        Assert.AreEqual(9, d.Column);
    }

    /// <summary>Importance and order survive; errors drop only their own declaration.</summary>
    [Test]
    public void ImportanceAndOrderAreKeptAndErrorsDoNotStopCompiler()
    {
        var (bag, block) = Compile(
            Decl("order", "2", important: true),
            Decl("flex-direction", "12"),
            Decl("flex-grow", "3"),
            Decl("zzzz", "1"),
            Decl("gap", "8px 16px"));
        Assert.AreEqual(3, block.Properties.Length);
        Assert.AreEqual("order", block.Properties[0].Property.Name);
        Assert.IsTrue(block.Properties[0].Important);
        Assert.AreEqual("flex-grow", block.Properties[1].Property.Name);
        Assert.IsFalse(block.Properties[1].Important);
        Assert.AreEqual("gap", block.Properties[2].Property.Name);
        Assert.AreEqual(2, bag.Items.Count);
        Assert.AreEqual("CSS011", bag.Items[0].Code);
        Assert.AreEqual("CSS010", bag.Items[1].Code);
    }

    /// <summary>Suggest finds the nearest name, and null for nonsense.</summary>
    [Test]
    public void SuggestFindsFlexGrowAndNothingForZzzz()
    {
        Assert.AreEqual("flex-grow", PropertyRegistry.Suggest("flex-grwo"));
        Assert.IsNull(PropertyRegistry.Suggest("zzzz"));
    }

    /// <summary>Ties keep table order; very long nonsense suggests nothing.</summary>
    [Test]
    public void SuggestKeepsTableOrderOnTies()
    {
        Assert.AreEqual("flex-grow", PropertyRegistry.Suggest("flex-gro"));
        Assert.AreEqual("order", PropertyRegistry.Suggest("orde"));
        Assert.IsNull(PropertyRegistry.Suggest(new string('z', 41)));
    }

    /// <summary>Seeded random declaration sets never throw and never invent declarations.</summary>
    [Test]
    public void SeededFuzzNeverThrows()
    {
        var random = new SeededRandom(12345);
        string[] names = ["flex-direction", "flex-grow", "order", "gap", "flex", "colr", "float", "--x", "-webkit-foo", "zzzz", ""];
        string[] values = ["row", "12", "var(--x)", "inherit", "1e9", "NaN", "!!", "8px 16px", "", "  ", "-1px"];
        for (int i = 0; i < 2000; i++)
        {
            var declarations = new List<Declaration>();
            int count = random.Next(0, 8);
            for (int j = 0; j < count; j++)
                declarations.Add(Decl(names[random.Next(names.Length)], values[random.Next(values.Length)], random.Next(2) == 0, line: j + 1));
            var (bag, block) = Compile(declarations.ToArray());
            Assert.IsNotNull(block);
            Assert.IsNotNull(bag);
            Assert.LessOrEqual(block.Properties.Length + block.Variables.Length, declarations.Count);
        }
    }

    /// <summary>Five thousand valid declarations compile without diagnostics.</summary>
    [Test]
    public void LoadManyDeclarationsCompletes()
    {
        var declarations = new List<Declaration>(5000);
        for (int i = 0; i < 5000; i++) declarations.Add(Decl("flex-grow", "1", line: i + 1, column: 1));
        var (bag, block) = Compile(declarations.ToArray());
        Assert.IsEmpty(bag.Items);
        Assert.AreEqual(5000, block.Properties.Length);
    }

    /// <summary>Prefixed and picture-changing names report with the right hint.</summary>
    [TestCase("-webkit-transform", "write transform without the prefix")]
    [TestCase("-webkit-background-clip", "second element")]
    [TestCase("-webkit-something", "browser prefix")]
    [TestCase("tab-size", "8 characters")]
    [TestCase("font-variant", "text-transform")]
    public void NamesThatWouldChangeThePictureAreReported(string name, string hint)
    {
        var (bag, block) = Compile(Decl(name, "none"));
        Assert.IsEmpty(block.Properties);
        StringAssert.Contains(hint, bag.Items[0].Hint);
    }

    /// <summary>Text shadows are drawn in full, blur included, so nothing is reported.</summary>
    [TestCase("1px 1px 4px red")]
    [TestCase("1px 1px 0 red, 2px 2px red")]
    public void TextShadowsAreKeptWithoutAMessage(string value)
    {
        var (bag, block) = Compile(Decl("text-shadow", value));
        Assert.AreEqual(1, block.Properties.Length);
        Assert.AreEqual(0, bag.Items.Count);
    }

    /// <summary>A var() value is kept without a compile-time limit report; the limit is checked after substitution.</summary>
    [Test]
    public void VariableTextShadowIsKeptQuietAtCompileTime()
    {
        var (bag, block) = Compile(Decl("text-shadow", "var(--s)"));
        Assert.AreEqual(1, block.Properties.Length);
        Assert.AreEqual(0, bag.Items.Count);
    }

    /// <summary>Keywords that do nothing in their property are refused (CSS011).</summary>
    [TestCase("margin-left", "none")]
    [TestCase("margin-left", "max-content")]
    [TestCase("min-width", "min-content")]
    [TestCase("flex-basis", "none")]
    [TestCase("background-size", "none")]
    [TestCase("font", "small-caps 12px Arial")]
    public void WordsThatWouldDoNothingAreRefused(string name, string value)
    {
        var (bag, block) = Compile(Decl(name, value));
        Assert.IsEmpty(block.Properties);
        Assert.AreEqual("CSS011", bag.Items[0].Code);
    }
}
