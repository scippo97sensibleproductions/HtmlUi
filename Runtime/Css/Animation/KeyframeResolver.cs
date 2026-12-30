#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Computes what the keyframes of an animation mean for one element.</summary>
internal sealed class KeyframeResolver(DeclarationCompiler compiler, StyleResolver resolver, DiagnosticBag diagnostics)
{
    private static readonly LonghandHandler AnimationName = Array.Find(PropertyTable.Longhands, l => l.Name == "animation-name")!;

    private sealed record CompiledFrame(float Offset, DeclarationBlock Block);

    /// <summary>Compiled frames by animation name.</summary>
    private readonly Dictionary<string, CompiledFrame[]> frames = new(StringComparer.Ordinal);

    /// <summary>Names already reported missing, so CSS013 is written once per name.</summary>
    private readonly HashSet<string> missing = [];

    /// <summary>Scratch cascaded values reused for every frame.</summary>
    private readonly CascadedValues frameValues = new();

    /// <summary>Drops all compiled keyframes and missing-name reports; called when stylesheets change.</summary>
    public void Clear()
    {
        frames.Clear();
        missing.Clear();
    }

    /// <summary>Adds keyframes; they replace earlier ones of the same name.</summary>
    public void Add(KeyframesRule rule)
        => frames[rule.Name] = [.. rule.Frames.Select(f => new CompiledFrame(f.Offset, compiler.Compile(f.Declarations)))];

    /// <summary>One track for each property the keyframes set. Without a frame at 0% or 100% the element's own style stands there.</summary>
    public KeyframeTrack[] Resolve(AnimationSpec spec, CascadedValues values, ComputedStyle style, ComputedStyle? parent)
    {
        if (!frames.TryGetValue(spec.Name, out var compiled))
        {
            ReportMissing(spec.Name, values);
            return [];
        }
        var stops = new SortedDictionary<int, List<KeyframeStop>>();
        foreach (var frame in compiled)
        {
            frameValues.SetToKeyframe(values, frame.Block);
            var frameStyle = resolver.Resolve(frameValues.Winners, frameValues.Variables, parent);
            var easing = SetsEasing(frame.Block) ? frameStyle.AnimationLists.Easings[0] : spec.Easing;
            foreach (int index in frameValues.KeyframeSlots) StopsOf(stops, index).Add(new KeyframeStop(frame.Offset, frameStyle, easing));
        }

        var tracks = new List<KeyframeTrack>(stops.Count);
        foreach (var (index, list) in stops)
        {
            if (list[0].Offset > 0f) list.Insert(0, new KeyframeStop(0f, style, spec.Easing));
            if (list[^1].Offset < 1f || list.Count == 1) list.Add(new KeyframeStop(1f, style, spec.Easing));
            tracks.Add(new KeyframeTrack(PropertyTable.Longhands[index], [.. list]));
        }
        return [.. tracks];
    }

    /// <summary>Gets (creating if needed) the stop list for one property slot.</summary>
    private static List<KeyframeStop> StopsOf(SortedDictionary<int, List<KeyframeStop>> stops, int index)
    {
        if (!stops.TryGetValue(index, out var list)) stops.Add(index, list = []);
        return list;
    }

    /// <summary>True when the frame sets its own timing function (non-important only, matching SetToKeyframe).</summary>
    private static bool SetsEasing(DeclarationBlock block)
        => Array.Exists(block.Properties, p => !p.Important && p.Property.Name == "animation-timing-function");

    /// <summary>Reports CSS013 once per missing keyframes name, at the animation-name declaration.</summary>
    private void ReportMissing(string name, CascadedValues values)
    {
        if (!missing.Add(name)) return;
        var place = values[AnimationName]?.Source;
        diagnostics.Warn("CSS013", $"no @keyframes named '{name}'", $"add @keyframes {name} {{ from {{ ... }} to {{ ... }} }}", place?.Source ?? "", place?.Line ?? 0, place?.Column ?? 0);
    }
}
