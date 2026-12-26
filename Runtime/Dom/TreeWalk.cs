#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Dom;

/// <summary>The one walk through a part of the page, in the order of the source text. Deep pages cannot overflow the stack.</summary>
internal static class TreeWalk
{
    /// <summary>The start and everything inside it that is a T. With T = Element, text is left out.</summary>
    public static IEnumerable<T> From<T>(T start) where T : Node
    {
        var pending = new Stack<T>();
        pending.Push(start);
        while (pending.TryPop(out T? current))
        {
            yield return current;
            IReadOnlyList<Node> children = current.Children;
            for (int i = children.Count - 1; i >= 0; i--)
                if (children[i] is T child) pending.Push(child);
        }
    }
}
