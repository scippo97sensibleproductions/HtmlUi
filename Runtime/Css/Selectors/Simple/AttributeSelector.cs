#nullable enable
using System;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>An attribute selector; the operator decides how the value is compared.</summary>
internal sealed class AttributeSelector(string name, AttributeOperator op, string value, bool ignoreCase) : SimpleSelector
{
    /// <summary>Compares the attribute (lower-cased name) by the operator; absent attributes never match except… never.</summary>
    internal override bool Matches(Element element, Element? scope, SiblingIndex? siblings = null)
    {
        string? actual = element.GetAttribute(name);
        if (actual == null) return false;
        return op switch
        {
            AttributeOperator.Exists => true,
            AttributeOperator.Equals => string.Equals(actual, value, Comparison()),
            AttributeOperator.Includes => value.Length > 0 && HasWord(actual, value),
            AttributeOperator.Dash => string.Equals(actual, value, Comparison()) || HasDashPrefix(actual, value),
            AttributeOperator.Prefix => value.Length > 0 && actual.StartsWith(value, Comparison()),
            AttributeOperator.Suffix => value.Length > 0 && actual.EndsWith(value, Comparison()),
            AttributeOperator.Contains => value.Length > 0 && actual.IndexOf(value, Comparison()) >= 0,
            _ => false,
        };
    }

    /// <summary>The comparison mode from the trailing <c>i</c> flag.</summary>
    private StringComparison Comparison()
        => ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>True for the <c>|=</c> test: the value itself or the value followed by '-'.</summary>
    private bool HasDashPrefix(string actual, string prefix)
        => actual.Length > prefix.Length && actual[prefix.Length] == '-' && actual.StartsWith(prefix, Comparison());

    /// <summary>True when the word appears as a whole whitespace-separated token (<c>~=</c>).</summary>
    private bool HasWord(string actual, string word)
    {
        int i = 0;
        while (i < actual.Length)
        {
            while (i < actual.Length && IsSpace(actual[i])) i++;
            int start = i;
            while (i < actual.Length && !IsSpace(actual[i])) i++;
            if (i > start && actual.AsSpan(start, i - start).Equals(word, Comparison())) return true;
        }
        return false;
    }

    private static bool IsSpace(char c) => c is ' ' or '\t' or '\n' or '\r' or '\f';
}
