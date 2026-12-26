#nullable enable
using System;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>A structural pseudo-class: what an element is among its siblings.</summary>
internal sealed class StructuralSelector(StructuralKind kind) : SimpleSelector
{
    internal override bool Matches(Element element, Element? scope, SiblingIndex? siblings = null) => kind switch
    {
        StructuralKind.FirstChild => element.PreviousElementSibling == null,
        StructuralKind.LastChild => element.NextElementSibling == null,
        StructuralKind.OnlyChild => element.PreviousElementSibling == null && element.NextElementSibling == null,
        StructuralKind.FirstOfType => IsEndOfType(element, siblings, fromEnd: false),
        StructuralKind.LastOfType => IsEndOfType(element, siblings, fromEnd: true),
        StructuralKind.OnlyOfType => IsEndOfType(element, siblings, fromEnd: false) && IsEndOfType(element, siblings, fromEnd: true),
        StructuralKind.Empty => element.Children == null || element.Children.Count == 0,
        StructuralKind.Root => element.OwnerDocument != null && ReferenceEquals(element, element.OwnerDocument.Root),
        StructuralKind.Link => string.Equals(element.TagName, "a", StringComparison.Ordinal) && element.HasAttribute("href"),
        StructuralKind.PlaceholderShown => FormControls.ShowsPlaceholder(element),
        _ => false,
    };

    /// <summary>True when the element is the first (or last) of its tag among its siblings.</summary>
    private static bool IsEndOfType(Element element, SiblingIndex? siblings, bool fromEnd)
        => (siblings?.Position(element, true, fromEnd) ?? SiblingIndex.Count(element, true, fromEnd)) == 1;
}
