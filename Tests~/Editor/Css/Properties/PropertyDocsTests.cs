using System;
using System.Collections.Generic;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Dom;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Properties;

/// <summary>Every documented property is complete and its example parses without a diagnostic.</summary>
internal sealed class PropertyDocsTests
{
    /// <summary>Every documented property name, one test case each.</summary>
    private static IEnumerable<string> Names => PropertyRegistry.All.Select(p => p.Name);

    /// <summary>Syntax, initial, description and example are all filled.</summary>
    [TestCaseSource(nameof(Names))]
    public void FieldsAreFilled(string name)
    {
        Assert.IsTrue(PropertyRegistry.TryGet(name, out var definition));
        Assert.IsNotNull(definition.Syntax, name);
        Assert.IsNotEmpty(definition.Syntax.Trim(), name);
        Assert.IsNotNull(definition.Initial, name);
        Assert.IsNotNull(definition.Description, name);
        Assert.IsNotEmpty(definition.Description.Trim(), name);
        Assert.IsNotNull(definition.Example, name);
        Assert.IsNotEmpty(definition.Example.Trim(), name);
    }

    /// <summary>Example parses without diagnostic.</summary>
    [TestCaseSource(nameof(Names))]
    public void ExampleParsesWithoutDiagnostic(string name)
    {
        Assert.IsTrue(PropertyRegistry.TryGet(name, out var definition));
        var bag = new DiagnosticBag();
        CssParser.Parse("a { " + definition.Example + " }", "t.css", 1, bag);
        Assert.AreEqual(0, bag.Items.Count,
            $"{name}: '{definition.Example}' gave {bag.Items.Count} diagnostic(s), first: {(bag.Items.Count > 0 ? bag.Items[0].ToString() : "")}");
    }

    /// <summary>Selector names are sorted and complete.</summary>
    [Test]
    public void SelectorNamesAreSortedAndComplete()
    {
        var names = SelectorNames.Names;
        Assert.IsNotEmpty(names);
        var copy = names.ToList();
        copy.Sort(StringComparer.Ordinal);
        CollectionAssert.AreEqual(copy, names);
        CollectionAssert.AllItemsAreUnique(names);
        foreach (string name in names)
            Assert.IsTrue(CssParser.Parse("a:" + name + " { color: red; }", "t.css", 1, new DiagnosticBag()) != null, name);
    }
}
