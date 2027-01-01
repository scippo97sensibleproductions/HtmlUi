#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>A structural pseudo-class: what an element is among its siblings.</summary>
internal sealed class StructuralSelector(StructuralKind kind) : SimpleSelector
{
    internal override bool Matches(Element element, Element? scope, SiblingIndex? siblings = null) => kind switch
    {
        StructuralKind.FirstChild => StylePlace.Of(element).PreviousElementSibling == null,
        StructuralKind.LastChild => StylePlace.Of(element).NextElementSibling == null,
        StructuralKind.OnlyChild => StylePlace.Of(element) is { PreviousElementSibling: null, NextElementSibling: null },
        StructuralKind.FirstOfType => IsEndOfType(element, siblings, fromEnd: false),
        StructuralKind.LastOfType => IsEndOfType(element, siblings, fromEnd: true),
        StructuralKind.OnlyOfType => IsEndOfType(element, siblings, fromEnd: false) && IsEndOfType(element, siblings, fromEnd: true),
        StructuralKind.Empty => IsEmpty(element),
        StructuralKind.Root => element.OwnerDocument != null && ReferenceEquals(element, element.OwnerDocument.Root),
        StructuralKind.Link => string.Equals(element.TagName, "a", StringComparison.Ordinal) && element.HasAttribute("href"),
        StructuralKind.PlaceholderShown => FormControls.ShowsPlaceholder(element),
        StructuralKind.Valid => FormControls.IsValid(element),
        StructuralKind.Invalid => !FormControls.IsValid(element),
        StructuralKind.Required => FormControls.IsControl(element) && element.HasAttribute("required"),
        StructuralKind.Optional => FormControls.IsControl(element) && !element.HasAttribute("required"),
        _ => false,
    };

    /// <summary>True when the element has no children at all, or only empty text nodes.</summary>
    private static bool IsEmpty(Element element)
    {
        List<Node> children = element.ChildList;
        if (children.Count == 0) return true;
        for (int i = 0; i < children.Count; i++)
        {
            var child = children[i];
            if (child is TextNode text && text.Data.Length == 0) continue;
            return false;
        }
        return true;
    }

    /// <summary>True when the element is the first (or last) of its tag among its siblings.</summary>
    private static bool IsEndOfType(Element element, SiblingIndex? siblings, bool fromEnd)
        => (siblings?.Position(StylePlace.Of(element), true, fromEnd) ?? SiblingIndex.Count(StylePlace.Of(element), true, fromEnd)) == 1;
}
