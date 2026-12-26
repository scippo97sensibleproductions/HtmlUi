#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Rules sorted by what their last compound asks for, so an element only meets rules that could fit.</summary>
internal sealed class RuleBuckets
{
    /// <summary>Rules whose last compound carries this id.</summary>
    private readonly Dictionary<string, List<IndexedRule>> byId = new(StringComparer.Ordinal);

    /// <summary>Rules whose last compound carries this class.</summary>
    private readonly Dictionary<string, List<IndexedRule>> byClass = new(StringComparer.Ordinal);

    /// <summary>Rules whose last compound carries this tag.</summary>
    private readonly Dictionary<string, List<IndexedRule>> byTag = new(StringComparer.Ordinal);

    /// <summary>Rules with no id/class/tag to file by; every element tests them.</summary>
    private readonly List<IndexedRule> others = [];

    /// <summary>Files a rule under the strongest simple selector of its last compound (id, then class, then tag, else catch-all).</summary>
    public void Add(IndexedRule rule)
    {
        string? id = null, className = null, tag = null;
        foreach (var part in rule.Selector.Compounds[^1].Parts)
        {
            if (part is IdSelector idPart) id = idPart.Name;
            if (part is ClassSelector classPart) className = classPart.Name;
            if (part is TagSelector tagPart) tag = tagPart.Name;
        }
        if (id != null) Add(byId, id, rule);
        else if (className != null) Add(byClass, className, rule);
        else if (tag != null) Add(byTag, tag, rule);
        else others.Add(rule);
    }

    /// <summary>Adds what matches the element, in no particular order.</summary>
    public void Collect(Element element, SiblingIndex siblings, List<MatchedBlock> result)
    {
        if (element.Id is { Length: > 0 } id && byId.TryGetValue(id, out var rules)) Test(rules, element, siblings, result);
        foreach (string className in element.ClassList.Names)
            if (byClass.TryGetValue(className, out rules)) Test(rules, element, siblings, result);
        if (byTag.TryGetValue(element.TagName, out rules)) Test(rules, element, siblings, result);
        Test(others, element, siblings, result);
    }

    /// <summary>Tests every rule of one bucket and appends the hits.</summary>
    private static void Test(List<IndexedRule> rules, Element element, SiblingIndex siblings, List<MatchedBlock> result)
    {
        foreach (var rule in rules)
            if (SelectorMatcher.Matches(rule.Selector, element, null, siblings)) result.Add(rule.Match);
    }

    /// <summary>Appends a rule to the list for one key, creating it on first use.</summary>
    private static void Add(Dictionary<string, List<IndexedRule>> buckets, string key, IndexedRule rule)
    {
        if (!buckets.TryGetValue(key, out var rules)) buckets.Add(key, rules = []);
        rules.Add(rule);
    }
}
