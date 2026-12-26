#nullable enable

using System.Collections.Generic;

namespace HtmlUi.Dom;

/// <summary>Stack of elements still open while parsing; owns implied-end-tag rules before diagnostics.</summary>
internal sealed class OpenElements
{
    private readonly List<Element> stack = [];

    /// <summary>How many elements are currently open.</summary>
    internal int Count => stack.Count;

    /// <summary>The innermost open element, or null when nothing is open.</summary>
    internal Element? Current => stack.Count == 0 ? null : stack[^1];

    /// <summary>Topmost element at a 0-based stack position, or null outside the stack.</summary>
    internal Element? At(int index) => index >= 0 && index < stack.Count ? stack[index] : null;

    /// <summary>Opens an element (it becomes <see cref="Current"/>).</summary>
    internal void Push(Element element) => stack.Add(element);

    /// <summary>Closes everything, for example at the end of a parse.</summary>
    internal void Clear() => stack.Clear();

    /// <summary>True when this exact element instance is open.</summary>
    internal bool Contains(Element element)
    {
        foreach (Element open in stack)
            if (ReferenceEquals(open, element)) return true;
        return false;
    }

    /// <summary>Stack position of this element instance, or -1.</summary>
    internal int IndexOf(Element element)
    {
        for (int i = 0; i < stack.Count; i++)
            if (ReferenceEquals(stack[i], element)) return i;
        return -1;
    }

    /// <summary>Stack position of the innermost open element with this tag, or -1.</summary>
    internal int IndexOfTag(string tag)
    {
        for (int i = stack.Count - 1; i >= 0; i--)
            if (stack[i].TagName == tag) return i;
        return -1;
    }

    /// <summary>Removes the element at the index together with everything above it.</summary>
    internal void PopAt(int index)
    {
        if (index < 0 || index >= stack.Count) return;
        stack.RemoveRange(index, stack.Count - index);
    }

    /// <summary>Elements above an index, innermost first, for unclosed-element reports.</summary>
    internal IEnumerable<Element> Above(int index)
    {
        for (int i = stack.Count - 1; i > index; i--) yield return stack[i];
    }

    /// <summary>Every open element, innermost first, for end-of-input reports.</summary>
    internal IEnumerable<Element> AllInnermostFirst()
    {
        for (int i = stack.Count - 1; i >= 0; i--) yield return stack[i];
    }

    /// <summary>Closes an earlier li when a new li starts in the same list scope.</summary>
    internal void CloseListItem()
    {
        for (int i = stack.Count - 1; i >= 0; i--)
        {
            string tag = stack[i].TagName;
            if (tag is "ul" or "ol") break;
            if (tag == "li") { PopAt(i); return; }
        }
    }

    /// <summary>Closes an open option when the next option of the same select starts.</summary>
    internal void CloseOption()
    {
        for (int i = stack.Count - 1; i >= 0; i--)
        {
            if (stack[i].TagName == "option") { PopAt(i); return; }
            if (stack[i].TagName == "select") break;
        }
    }

    /// <summary>Closes an open p when a block-level element starts.</summary>
    internal void CloseParagraphForBlock()
    {
        for (int i = stack.Count - 1; i >= 0; i--)
        {
            string tag = stack[i].TagName;
            if (tag == "p") { PopAt(i); return; }
            if (tag is "button" or "body" or "html") break;
        }
    }

    /// <summary>Applies the implied-end-tag rules for a starting tag.</summary>
    internal void ApplyImpliedClose(string tag)
    {
        if (tag == "li") CloseListItem();
        if (tag == "option") CloseOption();
        if (HtmlTags.IsBlock(tag)) CloseParagraphForBlock();
    }
}