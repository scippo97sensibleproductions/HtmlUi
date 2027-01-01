#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Computes the style of one element from its winning declarations and the style of its parent.</summary>
internal sealed class StyleResolver(DiagnosticBag diagnostics)
{
    private const float InitialFontSize = 16f;

    /// <summary>The style "above" the root element: initial values with black text.</summary>
    private static readonly ComputedStyle AboveRoot = ComputedStyle.Initial(Color4.Black);

    /// <summary>Shorthands of the current element, each applied once to a style of its own; null when the value is invalid.</summary>
    private readonly Dictionary<CompiledDeclaration, ComputedStyle?> shorthands = [];

    /// <summary>Cap on remembered CSS012 reports; keyed by source position so fresh declarations cannot grow it forever.</summary>
    private const int MaxReported = 1024;
    private readonly HashSet<(string Source, int Line, int Column, string Message)> reported = [];

    /// <summary>Substituted values already limit-checked, so many elements sharing one declaration check it once.</summary>
    private readonly HashSet<(string Source, int Line, int Column, string Value)> limitChecked = [];

    /// <summary>Forgets CSS012/CSS014 reports; called when the stylesheets are dropped so dead declarations are not retained.</summary>
    internal void ClearReports()
    {
        reported.Clear();
        limitChecked.Clear();
    }

    /// <summary>Viewport width in CSS px, for vw units.</summary>
    public float ViewportWidth { get; set; }

    /// <summary>Viewport height in CSS px, for vh units.</summary>
    public float ViewportHeight { get; set; }

    /// <summary>Size of 1rem below the root element.</summary>
    public float RootFontSize { get; set; } = InitialFontSize;

    /// <summary>The computed style. The winners are indexed by <see cref="LonghandHandler.Index"/>; the parent is null for the root element.</summary>
    public ComputedStyle Resolve(IReadOnlyList<CompiledDeclaration?> winners, Dictionary<string, string> ownVariables, ComputedStyle? parent)
        => Resolve(winners, ownVariables, parent, dir: null);

    /// <summary>With the element's dir attribute: it seeds direction below any CSS value.</summary>
    public ComputedStyle Resolve(IReadOnlyList<CompiledDeclaration?> winners, Dictionary<string, string> ownVariables, ComputedStyle? parent, string? dir)
    {
        shorthands.Clear();
        float rem = parent == null ? InitialFontSize : RootFontSize;
        var parentStyle = parent ?? AboveRoot;
        var variables = VariableScope.Create(ownVariables, parentStyle.Variables ?? VariableScope.Empty);
        var parentContext = ContextOf(parentStyle, rem);

        // Font size and colour come first: em and currentColor in all other values refer to them.
        var seed = ComputedStyle.Initial(parentStyle.Color);
        var seedSource = new Source(parentStyle, variables, parentContext, parentContext);
        foreach (var longhand in PropertyTable.Longhands)
            if (longhand.IsRelativeToParent) Set(longhand, winners[longhand.Index], seed, seedSource);

        // The seed already holds initial values everywhere except the relative-to-parent slots, so it becomes the style.
        var style = seed;
        style.Variables = variables;
        var source = new Source(parentStyle, variables, parentContext, ContextOf(seed, rem));
        foreach (var longhand in PropertyTable.Longhands) Set(longhand, winners[longhand.Index], style, source);
        int directionIndex = DirectionIndex();
        if (!string.IsNullOrEmpty(dir) && (directionIndex < 0 || winners[directionIndex] == null))
            style.Direction = dir.Equals("rtl", StringComparison.OrdinalIgnoreCase) ? Direction.Rtl : Direction.Ltr;

        StyleAdjuster.Apply(style, parent);
        return style;
    }

    /// <summary>The slot of the direction longhand, for the dir-attribute seed.</summary>
    private static int DirectionIndex()
    {
        foreach (var longhand in PropertyTable.Longhands)
            if (longhand.Name == "direction") return longhand.Index;
        return -1;
    }

    /// <summary>What the values of an element may refer to.</summary>
    private readonly record struct Source(ComputedStyle Parent, IReadOnlyDictionary<string, string> Variables, ValueContext ParentContext, ValueContext OwnContext)
    {
        public ValueContext ContextFor(PropertyHandler property) => property.IsRelativeToParent ? ParentContext : OwnContext;
    }

    /// <summary>The value context (em/rem/viewport/currentColor) of one style.</summary>
    private ValueContext ContextOf(ComputedStyle style, float rem) => new(style.FontSize, rem, ViewportWidth, ViewportHeight, style.Color);

    /// <summary>Sets one value of a style that holds initial values.</summary>
    private void Set(LonghandHandler longhand, CompiledDeclaration? winner, ComputedStyle style, in Source source)
    {
        var keyword = CssWideKeyword.Unset;
        if (winner != null && TryReplaceVariables(winner, source, out string? value))
        {
            keyword = winner.HasVariables ? CssWideKeywords.Parse(value) : winner.Keyword;
            if (keyword == CssWideKeyword.None && !TrySetValue(longhand, winner, value, style, source)) keyword = CssWideKeyword.Unset;
        }
        if (keyword == CssWideKeyword.Inherit || keyword == CssWideKeyword.Unset && longhand.Inherited) longhand.Copy(source.Parent, style);
    }

    /// <summary>Applies a winner to one longhand slot, expanding a winning shorthand once per element then copying the slot.</summary>
    private bool TrySetValue(LonghandHandler longhand, CompiledDeclaration winner, string value, ComputedStyle style, in Source source)
    {
        if (winner.Property == longhand)
        {
            if (!longhand.TryApply(style, value, source.ContextFor(longhand))) return Refuse(winner, value);
            if (winner.HasVariables) CheckLimit(winner, longhand, value, source, applied: null);
            return true;
        }
        if (!shorthands.TryGetValue(winner, out var expanded))
        {
            expanded = ComputedStyle.Initial(source.OwnContext.CurrentColor);
            expanded.FontSize = source.OwnContext.FontSize;
            if (!winner.Property.TryApply(expanded, value, source.ContextFor(winner.Property)))
            {
                Refuse(winner, value);
                expanded = null;
            }
            else if (winner.HasVariables) CheckLimit(winner, winner.Property, value, source, expanded);
            shorthands.Add(winner, expanded);
        }
        if (expanded == null) return false;
        longhand.Copy(expanded, style);
        return true;
    }

    /// <summary>
    /// Reports CSS014 when a substituted value crosses the handler limit (a blurred shadow through var(),
    /// say). The check runs on a scratch style holding only this value, like the compile-time trial;
    /// <paramref name="applied"/> is that scratch already, for a shorthand expansion.
    /// </summary>
    private void CheckLimit(CompiledDeclaration winner, PropertyHandler handler, string value, in Source source, ComputedStyle? applied)
    {
        if (handler.LimitOf == null) return;
        var (src, line, column) = (winner.Source.Source, winner.Source.Line, winner.Source.Column);
        if (limitChecked.Count >= MaxReported || !limitChecked.Add((src, line, column, value))) return;
        ComputedStyle trial = applied ?? Scratch(handler, value, source);
        string? limit = handler.LimitOf(trial);
        if (limit == null) return;
        string message = $"{handler.Name}: {value.Trim()} is only partly drawn";
        if (reported.Count >= MaxReported || !reported.Add((src, line, column, message))) return;
        CssReports.PartlySupported(diagnostics, src, handler.Name, value, limit, line, column);
    }

    /// <summary>A fresh style with only this one value applied, for limit checks.</summary>
    private static ComputedStyle Scratch(PropertyHandler handler, string value, in Source source)
    {
        var scratch = ComputedStyle.Initial(source.OwnContext.CurrentColor);
        scratch.FontSize = source.OwnContext.FontSize;
        handler.TryApply(scratch, value, source.ContextFor(handler));
        return scratch;
    }

    private bool TryReplaceVariables(CompiledDeclaration winner, in Source source, [NotNullWhen(true)] out string? value)
    {
        value = winner.Value;
        if (!winner.HasVariables) return true;
        if (VariableResolver.TryResolve(winner.Value, source.Variables.GetValueOrDefault, out value)) return true;
        Report(winner, $"var() without a value in '{winner.Property.Name}: {winner.Value}'");
        return false;
    }

    /// <summary>Reports a value that became invalid only after var() substitution, and refuses it (false).</summary>
    private bool Refuse(CompiledDeclaration winner, string value)
    {
        Report(winner, $"invalid value '{value}' for '{winner.Property.Name}' after replacing var()");
        return false;
    }

    /// <summary>Reports CSS012 once per declaration site, so a bad var() used by many elements warns once.</summary>
    private void Report(CompiledDeclaration winner, string message)
    {
        var (source, line, column) = (winner.Source.Source, winner.Source.Line, winner.Source.Column);
        if (reported.Count >= MaxReported) return;
        if (!reported.Add((source, line, column, message))) return;
        diagnostics.Warn("CSS012", message, "define the variable on :root or give a fallback: var(--name, value)", source, line, column);
    }
}
