#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Engine;

/// <summary>Gives an element exactly the wanted children. Those that are already in the right order are not touched.</summary>
internal static class ChildOrder
{
    /// <summary>Removes, inserts and moves children until they are the wanted ones; false when they already were.</summary>
    public static bool Apply(Element parent, IReadOnlyList<Element> wanted)
    {
        if (IsApplied(parent, wanted)) return false;
        var places = new Dictionary<Element, int>(wanted.Count);
        for (int i = 0; i < wanted.Count; i++) places.Add(wanted[i], i);

        for (int i = parent.Children.Count - 1; i >= 0; i--)
            if (parent.Children[i] is not Element child || !places.ContainsKey(child)) parent.Children[i].Remove();

        var present = new int[parent.Children.Count];
        for (int i = 0; i < present.Length; i++) present[i] = places[(Element)parent.Children[i]];
        var staying = LongestRise(present);
        int next = 0;
        for (int i = 0; i < wanted.Count; i++)
        {
            if (next < staying.Length && staying[next] == i) next++;
            else parent.InsertBefore(wanted[i], next < staying.Length ? wanted[staying[next]] : null);
        }
        return true;
    }

    private static bool IsApplied(Element parent, IReadOnlyList<Element> wanted)
    {
        if (parent.Children.Count != wanted.Count) return false;
        for (int i = 0; i < wanted.Count; i++)
            if (!ReferenceEquals(parent.Children[i], wanted[i])) return false;
        return true;
    }

    /// <summary>The most numbers that already rise from left to right. Only the children that are not among them have to move.</summary>
    internal static int[] LongestRise(ReadOnlySpan<int> numbers)
    {
        // ends[n] is where the rise of length n + 1 with the smallest last number ends; before[] leads back through it.
        var ends = new int[numbers.Length];
        var before = new int[numbers.Length];
        int length = 0;
        for (int i = 0; i < numbers.Length; i++)
        {
            int low = 0, high = length;
            while (low < high)
            {
                int middle = (low + high) / 2;
                if (numbers[ends[middle]] < numbers[i]) low = middle + 1;
                else high = middle;
            }
            before[i] = low > 0 ? ends[low - 1] : -1;
            ends[low] = i;
            if (low == length) length++;
        }
        var rise = new int[length];
        for (int at = length > 0 ? ends[length - 1] : -1; at >= 0; at = before[at]) rise[--length] = numbers[at];
        return rise;
    }
}
