#nullable enable
using System.Collections.Generic;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Results of measuring and laying out one box. Only the last input describes where its content is now.</summary>
internal sealed class LayoutCache
{
    /// <summary>A box in a parent that changes its size gets new inputs all the time, so old ones are dropped.</summary>
    private const int MaxResults = 16;

    // A box is measured for a handful of inputs, so looking through them beats a dictionary for every box.
    private readonly List<(LayoutInput Input, BoxResult Result)> results = [];
    private LayoutInput? current;
    private SizeRange? content;
    private (Display Display, bool IsFlexItem) place;

    /// <summary>Content width range, once measured. Measuring moves the content around, so it has to be laid out again afterwards.</summary>
    public SizeRange? Content
    {
        get => content;
        set => (content, current) = (value, null);
    }

    /// <summary>Forgets everything when the parent treats the box in another way than before.</summary>
    public void UseFor(Display display, bool isFlexItem)
    {
        if (place == (display, isFlexItem)) return;
        place = (display, isFlexItem);
        results.Clear();
        (content, current) = (null, null);
    }

    /// <summary>A result for an input laid out at any time.</summary>
    public bool TryGetAny(in LayoutInput input, out BoxResult result)
    {
        foreach (var entry in results)
        {
            if (entry.Input != input) continue;
            result = entry.Result;
            return true;
        }
        result = default;
        return false;
    }

    /// <summary>A result only when the content still is arranged for this input.</summary>
    public bool TryGetCurrent(in LayoutInput input, out BoxResult result)
    {
        result = default;
        return current == input && TryGetAny(input, out result);
    }

    /// <summary>Remembers a result under its input, evicting the oldest when full.</summary>
    public void Store(in LayoutInput input, in BoxResult result)
    {
        int known = results.Count - 1;
        while (known >= 0 && results[known].Input != input) known--;
        if (known >= 0) results[known] = (input, result);
        else
        {
            if (results.Count == MaxResults) results.RemoveAt(0);
            results.Add((input, result));
        }
        current = input;
    }
}
