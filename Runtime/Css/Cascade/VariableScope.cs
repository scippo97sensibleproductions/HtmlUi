#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Css;

/// <summary>
/// The custom properties visible to one element: the parent's scope overlaid with the element's own declarations after
/// var() substitution. A reference always means the value on this element, never the parent's. A property whose value is
/// invalid (unresolvable, "initial", or part of a circle) is missing, so that whoever refers to it uses the fallback.
/// </summary>
internal sealed class VariableScope
{
    /// <summary>The shared empty scope of the root element, so an absent scope is never null.</summary>
    internal static readonly IReadOnlyDictionary<string, string> Empty = new Dictionary<string, string>(0);

    /// <summary>Longer chains of references are invalid; they would use up the stack.</summary>
    private const int MaxDepth = 512;

    private const int NoCircle = int.MaxValue;

    private readonly Dictionary<string, string> own;
    private readonly IReadOnlyDictionary<string, string> inherited;

    /// <summary>What the own properties mean, as far as they are known; null for invalid ones.</summary>
    private readonly Dictionary<string, string?> values;

    /// <summary>The properties being resolved right now, with their depth. A reference back to one of them closes a circle.</summary>
    private readonly Dictionary<string, int> open = [];

    /// <summary>The smallest depth that a circle found so far reaches back to.</summary>
    private int circleStart = NoCircle;

    /// <summary>Creates a resolving scope; values are computed lazily by <see cref="Find"/>.</summary>
    private VariableScope(Dictionary<string, string> own, IReadOnlyDictionary<string, string> inherited)
    {
        this.own = own;
        this.inherited = inherited;
        values = new Dictionary<string, string?>(own.Count, StringComparer.Ordinal);
    }

    /// <summary>
    /// Builds the scope for one element. When the element declares no custom properties the inherited
    /// dictionary itself is returned, so the scope is shared with the parent and costs nothing.
    /// </summary>
    internal static IReadOnlyDictionary<string, string> Create(Dictionary<string, string>? own, IReadOnlyDictionary<string, string> inherited)
    {
        if (own is null || own.Count == 0) return inherited;
        var resolving = new VariableScope(own, inherited);
        var scope = new Dictionary<string, string>(inherited.Count + own.Count, StringComparer.Ordinal);
        foreach (var (name, value) in inherited) scope[name] = value;
        foreach (string name in own.Keys)
        {
            if (resolving.Find(name) is { } value) scope[name] = value;
            else scope.Remove(name);
        }
        return scope;
    }

    /// <summary>The final value of a property, or null when it has none.</summary>
    private string? Find(string name)
    {
        if (!own.TryGetValue(name, out string? raw)) return inherited.GetValueOrDefault(name);
        if (values.TryGetValue(name, out string? known)) return known;
        if (open.TryGetValue(name, out int start))
        {
            circleStart = Math.Min(circleStart, start);
            return null;
        }
        if (open.Count == MaxDepth) return null;

        int depth = open.Count, outerCircle = circleStart;
        circleStart = NoCircle;
        open.Add(name, depth);
        string? value = Compute(name, raw);
        open.Remove(name);
        if (circleStart <= depth) value = null; // A fallback does not save a member of a circle.
        circleStart = Math.Min(outerCircle, circleStart < depth ? circleStart : NoCircle);
        values[name] = value;
        return value;
    }

    private string? Compute(string name, string raw) => CssWideKeywords.Parse(raw) switch
    {
        CssWideKeyword.Initial => null,
        CssWideKeyword.Inherit or CssWideKeyword.Unset => inherited.GetValueOrDefault(name),
        _ => !VariableResolver.ContainsVariable(raw) ? raw : VariableResolver.TryResolve(raw, Find, out string resolved) ? resolved : null,
    };
}
