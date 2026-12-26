#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Remembers sibling positions while the tree does not change, so testing all children of a parent stays linear.</summary>
internal sealed class SiblingIndex
{
    private readonly Dictionary<Element, Place> places = [];

    /// <summary>1-based position among all siblings or those with the same tag, from the start or the end.</summary>
    internal int Position(Element element, bool ofType, bool fromEnd)
    {
        if (!places.TryGetValue(element, out var place))
        {
            AddSiblingsOf(element);
            place = places[element];
        }
        return (ofType, fromEnd) switch
        {
            (false, false) => place.Position,
            (false, true) => place.Family.Total - place.Position + 1,
            (true, false) => place.TypePosition,
            (true, true) => place.Family.TotalByTag[element.TagName] - place.TypePosition + 1,
        };
    }

    /// <summary>The same position for a single test, counted without a cache.</summary>
    internal static int Count(Element element, bool ofType, bool fromEnd)
    {
        int position = 1;
        for (var e = Step(element, fromEnd); e != null; e = Step(e, fromEnd))
            if (!ofType || e.TagName == element.TagName) position++;
        return position;
    }

    private static Element? Step(Element element, bool forward) => forward ? element.NextElementSibling : element.PreviousElementSibling;

    /// <summary>Walks to the first sibling and numbers the whole family (per tag included) in one pass.</summary>
    private void AddSiblingsOf(Element element)
    {
        var first = element;
        while (first.PreviousElementSibling is { } previous) first = previous;
        var family = new Family();
        for (var e = first; e != null; e = e.NextElementSibling)
        {
            int ofType = family.TotalByTag.GetValueOrDefault(e.TagName) + 1;
            family.TotalByTag[e.TagName] = ofType;
            places[e] = new Place(++family.Total, ofType, family);
        }
    }

    private readonly record struct Place(int Position, int TypePosition, Family Family);

    /// <summary>Counts of one sibling family: all children, and per tag.</summary>
    private sealed class Family
    {
        /// <summary>Total element siblings in the family.</summary>
        internal int Total { get; set; }

        /// <summary>Element siblings per tag name.</summary>
        internal Dictionary<string, int> TotalByTag { get; } = new(StringComparer.Ordinal);
    }
}
