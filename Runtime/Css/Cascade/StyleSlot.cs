#nullable enable
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace HtmlUi.Css;

/// <summary>The style of one element or pseudo-element and what it was computed from, so that it is only computed again when that changes.</summary>
internal sealed class StyleSlot
{
    private MatchedBlock[]? blocks;
    private StyleContext context;
    private AnimatedStyle? style;

    /// <summary>Made when it is first needed, because most pseudo-elements never exist.</summary>
    public AnimatedStyle Style => style ??= new AnimatedStyle();

    /// <summary>The style other layers read, or null.</summary>
    public ComputedStyle? Current => style?.Current;

    /// <summary>Takes over what the style depends on now; false when it is the same as last time.</summary>
    public bool TakeOver(List<MatchedBlock> nowBlocks, in StyleContext nowContext)
    {
        var span = CollectionsMarshal.AsSpan(nowBlocks);
        if (blocks != null && context == nowContext && span.SequenceEqual(blocks)) return false;
        blocks = span.ToArray();
        context = nowContext;
        return true;
    }
}
