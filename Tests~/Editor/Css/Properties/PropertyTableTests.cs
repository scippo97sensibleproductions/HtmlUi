using System;
using System.Collections.Generic;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Dom;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Properties;

/// <summary>Rules every property has to follow, checked for the whole table.</summary>
internal sealed class PropertyTableTests
{
    /// <summary>All handler names.</summary>
    private static IEnumerable<string> Names => PropertyTable.All.Select(p => p.Name);

    /// <summary>All longhand names.</summary>
    private static IEnumerable<string> LonghandNames => PropertyTable.Longhands.Select(p => p.Name);

    // Property names are ASCII keywords; fold A-Z by hand so the check never depends on the locale (CA1308).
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

    /// <summary>Names are unique and lower-case, as CSS requires.</summary>
    [Test] public void NamesAreUniqueAndLowerCase()
    {
        CollectionAssert.AllItemsAreUnique(Names);
        foreach (string name in Names) Assert.IsTrue(name == ToLowerAscii(name), name + " is not lower-case");
    }

    [TestCaseSource(nameof(Names))] public void IsDocumented(string name)
    {
        PropertyRegistry.TryGet(name, out var definition);
        Assert.IsNotEmpty(definition.Syntax);
        Assert.IsNotNull(definition.Initial);
        StringAssert.EndsWith(".", definition.Description);
        StringAssert.StartsWith(name + ": ", definition.Example);
        Assert.AreNotEqual(DirtyKind.None, definition.Affects);
    }

    [TestCaseSource(nameof(Names))] public void ExampleIsValidAndChangesTheStyle(string name)
    {
        PropertyRegistry.TryGet(name, out var definition);
        var style = PropertyCases.Apply(name, definition.Example[(name.Length + 2)..]);
        Assert.IsFalse(PropertyTable.Longhands.All(l => l.AreEqual(style, Fresh())), definition.Example);
    }

    [TestCaseSource(nameof(LonghandNames))] public void InitialValueParsesToTheInitialStyle(string name)
    {
        PropertyRegistry.TryGet(name, out var definition);
        var style = PropertyCases.Apply(name, definition.Initial);
        foreach (var longhand in PropertyTable.Longhands) Assert.IsTrue(longhand.AreEqual(style, Fresh()), longhand.Name);
    }

    [TestCaseSource(nameof(LonghandNames))] public void CopyMovesExactlyThisProperty(string name)
    {
        PropertyTable.TryGet(name, out var handler);
        var longhand = (LonghandHandler)handler;
        var from = PropertyCases.Apply(name, longhand.Example[(name.Length + 2)..]);
        var to = Fresh();
        Assert.IsFalse(longhand.AreEqual(from, to));
        longhand.Copy(from, to);
        foreach (var other in PropertyTable.Longhands) Assert.IsTrue(other.AreEqual(from, to), other.Name);
    }

    [TestCaseSource(nameof(LonghandNames))] public void BlendReachesBothEnds(string name)
    {
        PropertyTable.TryGet(name, out var handler);
        var longhand = (LonghandHandler)handler;
        ComputedStyle from = Fresh(), to = PropertyCases.Apply(name, longhand.Example[(name.Length + 2)..]), result = Fresh();
        longhand.Blend(from, to, 1f, result);
        Assert.IsTrue(longhand.AreEqual(to, result));
        longhand.Blend(from, to, 0f, result);
        Assert.IsTrue(longhand.AreEqual(from, result));
    }

    [TestCaseSource(nameof(Names))] public void NonsenseIsRefused(string name)
    {
        foreach (string value in new[] { "", " ", "!!", "(((", "12px 12px 12px 12px 12px 12px !", ",", "url(" })
            Assert.IsFalse(PropertyCases.Accepts(name, value), $"{name}: '{value}'");
    }

    /// <summary>Fresh initial style from the shared cases.</summary>
    private static ComputedStyle Fresh() => PropertyCases.FreshStyle();
}
