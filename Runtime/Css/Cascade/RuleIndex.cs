#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Finds the rules that apply to an element without trying all of them.</summary>
internal sealed class RuleIndex
{
    /// <summary>One bucket set per pseudo-element target.</summary>
    private readonly Dictionary<PseudoElement, RuleBuckets> buckets = new()
    {
        [PseudoElement.None] = new(), [PseudoElement.Before] = new(), [PseudoElement.After] = new(),
        [PseudoElement.Picker] = new(), [PseudoElement.PickerIcon] = new(),
        [PseudoElement.Placeholder] = new(), [PseudoElement.Selection] = new(),
    };

    /// <summary>By rule order: the last pass that kept the rule. Numbers instead of a set, because this runs for every element of every restyle.</summary>
    private int[] keptInPass = [];
    private int pass;

    /// <summary>Next source-order number handed out.</summary>
    private int nextOrder;

    /// <summary>Adds the rules of a stylesheet whose media condition holds; later sheets win over earlier ones.</summary>
    public void Add(Stylesheet sheet, bool isUserAgent, in MediaEnvironment environment, Func<StyleRule, DeclarationBlock> compile)
    {
        foreach (var rule in sheet.Rules)
        {
            int order = nextOrder++;
            if (rule.Media != null && !rule.Media.Matches(environment)) continue;
            var block = compile(rule);
            foreach (var selector in rule.Selectors.Complex)
                buckets[selector.PseudoElement].Add(new IndexedRule(selector, new MatchedBlock(block, isUserAgent, selector.Specificity, order)));
        }
    }

    /// <summary>Replaces the content of result by the blocks for the element or one of its pseudo-elements, weakest first.</summary>
    public void Collect(Element element, PseudoElement pseudo, SiblingIndex siblings, List<MatchedBlock> result)
    {
        result.Clear();
        buckets[pseudo].Collect(element, siblings, result);
        if (result.Count < 2) return;
        result.Sort(static (a, b) => (b.IsUserAgent, a.Specificity, a.Order).CompareTo((a.IsUserAgent, b.Specificity, b.Order)));
        KeepStrongestOfEachRule(result);
    }

    /// <summary>A rule whose selector list matches more than once counts with its highest specificity.</summary>
    private void KeepStrongestOfEachRule(List<MatchedBlock> sorted)
    {
        if (keptInPass.Length < nextOrder) keptInPass = new int[nextOrder];
        pass++;
        int start = sorted.Count;
        for (int i = sorted.Count - 1; i >= 0; i--)
        {
            ref int last = ref keptInPass[sorted[i].Order];
            if (last == pass) continue;
            last = pass;
            sorted[--start] = sorted[i];
        }
        sorted.RemoveRange(0, start);
    }
}
