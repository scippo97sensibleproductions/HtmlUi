using System;
using System.Collections.Generic;
using System.Globalization;
using HtmlUi.Css;
using HtmlUi.Dom;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Cascade;

/// <summary>Computing one element's style from winners: keywords, shorthand slots, var() and reporting.</summary>
internal sealed class StyleResolverTests
{
    private static CompiledDeclaration[] EmptyWinners() => new CompiledDeclaration[PropertyTable.Longhands.Length];

    /// <summary>Registered handler of a property name (longhand or shorthand).</summary>
    private static PropertyHandler Handler(string name)
    {
        foreach (PropertyHandler h in PropertyTable.All)
            if (h.Name == name) return h;
        throw new ArgumentException(name);
    }

    /// <summary>Registered longhand handler of a name.</summary>
    private static LonghandHandler Longhand(string name)
    {
        foreach (LonghandHandler l in PropertyTable.Longhands)
            if (l.Name == name) return l;
        throw new ArgumentException(name);
    }

    private static void Set(CompiledDeclaration[] winners, string longhand, string value,
        CssWideKeyword keyword = CssWideKeyword.None, bool hasVariables = false, PropertyHandler handler = null)
    {
        winners[Longhand(longhand).Index] = new CompiledDeclaration
        {
            Property = handler ?? Handler(longhand),
            Value = value,
            Keyword = keyword,
            HasVariables = hasVariables,
            Source = new Declaration { Property = longhand, Value = value, Source = "test.css", Line = 3, Column = 7 },
        };
    }

    /// <summary>Parent style with the given flex-grow for inheritance tests.</summary>
    private static ComputedStyle ParentWithFlexGrow(float grow)
    {
        var parent = ComputedStyle.Initial(Color4.Black);
        parent.FlexGrow = grow;
        parent.Variables = VariableScope.Empty;
        return parent;
    }

    [Test] public void RootGetsInitialValues()
    {
        var resolver = new StyleResolver(new DiagnosticBag());
        ComputedStyle style = resolver.Resolve(EmptyWinners(), new Dictionary<string, string>(), null);
        Assert.AreEqual(FlexDirection.Row, style.FlexDirection);
        Assert.AreEqual(0f, style.FlexGrow);
        Assert.AreEqual(1f, style.FlexShrink);
        Assert.AreEqual(Display.Block, style.Display, "the root is blockified");
        Assert.AreEqual(0f, style.OutlineWidth);
        Assert.AreEqual(new Edges<float>(0f), style.BorderWidth);
    }

    [Test] public void LonghandWinnerIsApplied()
    {
        var bag = new DiagnosticBag();
        var resolver = new StyleResolver(bag);
        var winners = EmptyWinners();
        Set(winners, "flex-grow", "2.5");
        ComputedStyle style = resolver.Resolve(winners, new Dictionary<string, string>(), null);
        Assert.AreEqual(2.5f, style.FlexGrow, 1e-6);
        Assert.AreEqual(0, bag.Items.Count);
    }

    [Test] public void ShorthandWinnerFillsEachSlot()
    {
        var resolver = new StyleResolver(new DiagnosticBag());
        var winners = EmptyWinners();
        PropertyHandler flex = Handler("flex");
        Set(winners, "flex-grow", "3 0 40px", handler: flex);
        Set(winners, "flex-shrink", "3 0 40px", handler: flex);
        Set(winners, "flex-basis", "3 0 40px", handler: flex);
        ComputedStyle style = resolver.Resolve(winners, new Dictionary<string, string>(), null);
        Assert.AreEqual((3f, 0f, Length.FromPx(40f)), (style.FlexGrow, style.FlexShrink, style.FlexBasis));
    }

    [Test] public void ShorthandScratchIsReusedAcrossItsLonghands()
    {
        var resolver = new StyleResolver(new DiagnosticBag());
        var winners = EmptyWinners();
        PropertyHandler flex = Handler("flex");
        Set(winners, "flex-grow", "2", handler: flex);
        Set(winners, "flex-shrink", "2", handler: flex);
        ComputedStyle style = resolver.Resolve(winners, new Dictionary<string, string>(), null);
        // The shorthand won only two of its longhands; the third keeps its initial value.
        Assert.AreEqual(2f, style.FlexGrow, 1e-6);
        Assert.AreEqual(1f, style.FlexShrink, 1e-6);
        Assert.AreEqual(Length.Auto, style.FlexBasis);
    }

    [Test] public void InheritCopiesTheParentValue()
    {
        var resolver = new StyleResolver(new DiagnosticBag());
        var winners = EmptyWinners();
        Set(winners, "flex-grow", "inherit", CssWideKeyword.Inherit);
        ComputedStyle style = resolver.Resolve(winners, new Dictionary<string, string>(), ParentWithFlexGrow(4f));
        Assert.AreEqual(4f, style.FlexGrow);
    }

    [Test] public void InitialKeepsTheInitialValue()
    {
        var resolver = new StyleResolver(new DiagnosticBag());
        var winners = EmptyWinners();
        Set(winners, "flex-grow", "initial", CssWideKeyword.Initial);
        ComputedStyle style = resolver.Resolve(winners, new Dictionary<string, string>(), ParentWithFlexGrow(4f));
        Assert.AreEqual(0f, style.FlexGrow);
    }

    [Test] public void UnsetKeepsInitialForNonInherited()
    {
        var resolver = new StyleResolver(new DiagnosticBag());
        var winners = EmptyWinners();
        Set(winners, "flex-grow", "unset", CssWideKeyword.Unset);
        ComputedStyle style = resolver.Resolve(winners, new Dictionary<string, string>(), ParentWithFlexGrow(4f));
        Assert.AreEqual(0f, style.FlexGrow, "flex-grow is not inherited, so unset means initial");
    }

    [Test] public void NoWinnerKeepsInitialForNonInherited()
    {
        var resolver = new StyleResolver(new DiagnosticBag());
        ComputedStyle style = resolver.Resolve(EmptyWinners(), new Dictionary<string, string>(), ParentWithFlexGrow(4f));
        Assert.AreEqual(0f, style.FlexGrow);
    }

    [Test] public void VariableIsSubstitutedFromOwnScope()
    {
        var resolver = new StyleResolver(new DiagnosticBag());
        var winners = EmptyWinners();
        Set(winners, "order", "var(--o)", hasVariables: true);
        ComputedStyle style = resolver.Resolve(winners, new Dictionary<string, string> { ["--o"] = "-3" }, null);
        Assert.AreEqual(-3, style.Order);
    }

    [Test] public void VariableFallbackIsUsedWhenMissing()
    {
        var resolver = new StyleResolver(new DiagnosticBag());
        var winners = EmptyWinners();
        Set(winners, "order", "var(--missing, 5)", hasVariables: true);
        ComputedStyle style = resolver.Resolve(winners, new Dictionary<string, string>(), null);
        Assert.AreEqual(5, style.Order);
    }

    [Test] public void VariableCanProduceACssWideKeyword()
    {
        var resolver = new StyleResolver(new DiagnosticBag());
        var winners = EmptyWinners();
        Set(winners, "flex-grow", "var(--k, inherit)", hasVariables: true);
        ComputedStyle style = resolver.Resolve(winners, new Dictionary<string, string>(), ParentWithFlexGrow(6f));
        Assert.AreEqual(6f, style.FlexGrow);
    }

    [Test] public void MissingVariableReportsOnceAndFallsBackToUnset()
    {
        var bag = new DiagnosticBag();
        var resolver = new StyleResolver(bag);
        var winners = EmptyWinners();
        Set(winners, "order", "var(--missing)", hasVariables: true);
        ComputedStyle style = resolver.Resolve(winners, new Dictionary<string, string>(), null);
        Assert.AreEqual(0, style.Order);
        Assert.AreEqual(1, bag.Items.Count);
        Assert.AreEqual("CSS012", bag.Items[0].Code);
        Assert.AreEqual(DiagnosticSeverity.Warning, bag.Items[0].Severity);
        StringAssert.Contains("var() without a value in 'order: var(--missing)'", bag.Items[0].Message);
        Assert.AreEqual("test.css", bag.Items[0].Source);
        Assert.AreEqual(3, bag.Items[0].Line);
        Assert.AreEqual(7, bag.Items[0].Column);
    }

    [Test] public void RefusedValueReportsOnceAndFallsBackToUnset()
    {
        var bag = new DiagnosticBag();
        var resolver = new StyleResolver(bag);
        var winners = EmptyWinners();
        Set(winners, "order", "not-a-number", hasVariables: true);
        ComputedStyle style = resolver.Resolve(winners, new Dictionary<string, string>(), null);
        Assert.AreEqual(0, style.Order);
        Assert.AreEqual(1, bag.Items.Count);
        StringAssert.Contains("invalid value 'not-a-number' for 'order' after replacing var()", bag.Items[0].Message);
    }

    /// <summary>A blurred shadow arriving through var() is drawn in full, so nothing is reported.</summary>
    [Test] public void VariableBlurredTextShadowIsClean()
    {
        var bag = new DiagnosticBag();
        var resolver = new StyleResolver(bag);
        var winners = EmptyWinners();
        Set(winners, "text-shadow", "var(--s)", hasVariables: true);
        var variables = new Dictionary<string, string> { ["--s"] = "1px 1px 4px red" };
        ComputedStyle style = resolver.Resolve(winners, variables, null);
        Assert.AreEqual(1, style.TextShadows.Length);
        Assert.AreEqual(4f, style.TextShadows[0].Blur);
        Assert.AreEqual(0, bag.Items.Count);
    }

    /// <summary>A sharp shadow through var() is clean: no CSS014 for a value that is fully drawn.</summary>
    [Test] public void VariableSharpTextShadowIsClean()
    {
        var bag = new DiagnosticBag();
        var resolver = new StyleResolver(bag);
        var winners = EmptyWinners();
        Set(winners, "text-shadow", "var(--s)", hasVariables: true);
        ComputedStyle style = resolver.Resolve(winners, new Dictionary<string, string> { ["--s"] = "4px 4px 0 var(--pink, red), 9px 9px 0 #000" }, null);
        Assert.AreEqual(2, style.TextShadows.Length);
        Assert.AreEqual(0, bag.Items.Count);
    }

    [Test] public void NegativeFlexGrowIsRefused()
    {
        var bag = new DiagnosticBag();
        var resolver = new StyleResolver(bag);
        var winners = EmptyWinners();
        Set(winners, "flex-grow", "-1");
        ComputedStyle style = resolver.Resolve(winners, new Dictionary<string, string>(), null);
        Assert.AreEqual(0f, style.FlexGrow);
        Assert.AreEqual(1, bag.Items.Count);
    }

    [Test] public void GapKeepsRowAndColumnGapsSeparate()
    {
        var resolver = new StyleResolver(new DiagnosticBag()) { RootFontSize = 10f };
        var winners = EmptyWinners();
        PropertyHandler gap = Handler("gap");
        Set(winners, "row-gap", "1em 5%", handler: gap);
        Set(winners, "column-gap", "1em 5%", handler: gap);
        ComputedStyle style = resolver.Resolve(winners, new Dictionary<string, string>(), null);
        // 1em resolves against the element's own font size, which is still the initial 16px here,
        // because no font-size longhand exists yet. The axes must not be swapped.
        Assert.AreEqual(Length.FromPx(16f), style.RowGap);
        Assert.AreEqual(Length.FromPercent(5f), style.ColumnGap);
    }

    [Test] public void VariablesFlowIntoTheComputedStyle()
    {
        var resolver = new StyleResolver(new DiagnosticBag());
        ComputedStyle root = resolver.Resolve(EmptyWinners(), new Dictionary<string, string> { ["--o"] = "7" }, null);
        var winners = EmptyWinners();
        Set(winners, "order", "var(--o)", hasVariables: true);
        ComputedStyle child = resolver.Resolve(winners, new Dictionary<string, string>(), root);
        Assert.AreEqual(7, child.Order);
        Assert.AreSame(root.Variables, child.Variables, "a child without own variables shares the parent scope");
    }

    [Test] public void SeededFuzzNeverThrows()
    {
        var random = new SeededRandom(98765);
        string[] values = ["0", "-1", "2.5", "abc", "var(--x)", "var(--x, 3)", "1e9", "NaN", "inherit", "initial", "unset", "", "row", "column"];
        for (int trial = 0; trial < 3000; trial++)
        {
            var bag = new DiagnosticBag();
            var resolver = new StyleResolver(bag) { RootFontSize = 16f, ViewportWidth = 800f, ViewportHeight = 600f };
            var winners = EmptyWinners();
            foreach (LonghandHandler l in PropertyTable.Longhands)
            {
                if (random.Next(2) == 0) continue;
                string v = values[random.Next(values.Length)];
                winners[l.Index] = new CompiledDeclaration
                {
                    Property = Handler(l.Name), Value = v,
                    HasVariables = v.Contains("var(", StringComparison.Ordinal),
                    Keyword = v switch { "inherit" => CssWideKeyword.Inherit, "initial" => CssWideKeyword.Initial, "unset" => CssWideKeyword.Unset, _ => CssWideKeyword.None },
                    Source = new Declaration { Property = l.Name, Value = v, Source = "fuzz.css", Line = 1, Column = 1 },
                };
            }
            ComputedStyle style = resolver.Resolve(winners, new Dictionary<string, string> { ["--x"] = "-2" }, null);
            Assert.IsNotNull(style);
        }
    }

    [Test] public void ThousandsOfElementsResolve()
    {
        var resolver = new StyleResolver(new DiagnosticBag());
        var winners = EmptyWinners();
        Set(winners, "flex-grow", "1");
        Set(winners, "order", "var(--o)", hasVariables: true);
        for (int i = 0; i < 5000; i++)
        {
            ComputedStyle style = resolver.Resolve(winners, new Dictionary<string, string> { ["--o"] = i.ToString(CultureInfo.InvariantCulture) }, null);
            Assert.AreEqual(i, style.Order);
        }
    }
}
