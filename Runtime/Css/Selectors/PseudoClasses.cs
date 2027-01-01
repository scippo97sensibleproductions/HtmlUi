#nullable enable
using System.Diagnostics.CodeAnalysis;
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>The single table mapping pseudo-class names to factories, so a new one needs one row.</summary>
internal static class PseudoClasses
{
    internal static readonly PseudoClassDef[] All =
    [
        new("hover", State(ElementState.Hover, true, false)),
        new("active", State(ElementState.Active, true, false)),
        new("focus", State(ElementState.Focus, true, false)),
        new("focus-visible", State(ElementState.FocusVisible, true, false)),
        new("focus-within", State(ElementState.FocusWithin, true, false)),
        new("disabled", State(ElementState.Disabled, true, true)),
        new("enabled", State(ElementState.Disabled, false, true)),
        new("checked", State(ElementState.Checked, true, false)),
        new("dragging", State(ElementState.Dragging, true, false)),
        new("drag-over", State(ElementState.DragOver, true, false)),
        new("drag-image", State(ElementState.DragImage, true, false)),
        new("open", static (_, _, _, _) => new OpenSelector()),
        new("link", Structural(StructuralKind.Link)),
        new("first-child", Structural(StructuralKind.FirstChild)),
        new("last-child", Structural(StructuralKind.LastChild)),
        new("only-child", Structural(StructuralKind.OnlyChild)),
        new("first-of-type", Structural(StructuralKind.FirstOfType)),
        new("last-of-type", Structural(StructuralKind.LastOfType)),
        new("only-of-type", Structural(StructuralKind.OnlyOfType)),
        new("empty", Structural(StructuralKind.Empty)),
        new("root", Structural(StructuralKind.Root)),
        new("placeholder-shown", Structural(StructuralKind.PlaceholderShown)),
        new("valid", Structural(StructuralKind.Valid)),
        new("invalid", Structural(StructuralKind.Invalid)),
        new("required", Structural(StructuralKind.Required)),
        new("optional", Structural(StructuralKind.Optional)),
        new("nth-child", Nth(false, false)),
        new("nth-last-child", Nth(true, false)),
        new("nth-of-type", Nth(false, true)),
        new("nth-last-of-type", Nth(true, true)),
        new("is", Matching(MatchingKind.Is, forgiving: true)),
        new("where", Matching(MatchingKind.Where, forgiving: true)),
        new("not", Matching(MatchingKind.Not, forgiving: false)),
        new("has", HasFactory),
    ];

    /// <summary>Name lookup over <see cref="All"/>.</summary>
    private static readonly Dictionary<string, PseudoClassDef> Map = Build();

    /// <summary>Reports whether the lower-cased name is supported.</summary>
    internal static bool IsKnown(string name) => Map.ContainsKey(name);

    /// <summary>Resolves a name to its definition, or false when unknown.</summary>
    internal static bool TryGet(string name, [NotNullWhen(true)] out PseudoClassDef? def) => Map.TryGetValue(name, out def);

    /// <summary>What to write instead of an unknown name.</summary>
    internal static string UnknownNameHint(string name) => NameSuggestion.Best(name, Map.Keys) is { } meant
        ? $"did you mean :{meant}?"
        : "supported are :" + string.Join(" :", Map.Keys);

    /// <summary>Indexes <see cref="All"/> by name for lookup.</summary>
    private static Dictionary<string, PseudoClassDef> Build()
    {
        var d = new Dictionary<string, PseudoClassDef>(All.Length, StringComparer.Ordinal);
        for (int i = 0; i < All.Length; i++) d[All[i].Name] = All[i];
        return d;
    }

    /// <summary>Factory for state pseudo-classes: the flag must be present (<paramref name="wanted"/>) or absent.</summary>
    private static PseudoFactory State(ElementState flag, bool wanted, bool formOnly)
        => (_, _, _, _) => new StateSelector(flag, wanted, formOnly);

    /// <summary>Factory for structural pseudo-classes (first-child, empty, root, …).</summary>
    private static PseudoFactory Structural(StructuralKind kind)
        => (_, _, _, _) => new StructuralSelector(kind);

    /// <summary>Factory for :nth-*: reads the parenthesised formula itself.</summary>
    private static PseudoFactory Nth(bool fromEnd, bool ofType)
        => (scanner, _, _, _) =>
        {
            scanner.SkipWsAndComments();
            if (scanner.Eof || scanner.Cur != '(') throw SelectorSyntaxException.At(scanner, "bad nth formula", "use an+b such as 2n+1");
            scanner.Advance();
            scanner.SkipWsAndComments();
            var sb = new System.Text.StringBuilder();
            while (!scanner.Eof && scanner.Cur != ')')
            {
                if (scanner.Cur == '(') throw SelectorSyntaxException.At(scanner, "bad nth formula", "use an+b such as 2n+1");
                sb.Append(scanner.Advance());
            }
            if (scanner.Eof) throw SelectorSyntaxException.At(scanner, "unclosed nth", "close the nth argument");
            scanner.Advance();
            if (!NthFormula.TryParse(DeclarationValue.StripComments(sb.ToString()), out var formula)) throw SelectorSyntaxException.At(scanner, "bad nth formula", "use odd, even, an integer, or an+b such as 2n+1");
            return new NthSelector(formula, fromEnd, ofType);
        };

    /// <summary>Factory for :is/:where/:not: reads a nested selector list as the argument.</summary>
    private static PseudoFactory Matching(MatchingKind kind, bool forgiving)
        => (scanner, depth, bag, source) =>
        {
            SelectorListReader.ExpectParen(scanner, "pseudo-class");
            var list = new SelectorListReader(scanner, depth + 1, bag, source).ReadList(forgiving, strictEmpty: kind == MatchingKind.Not);
            SelectorListReader.ExpectCloseParen(scanner);
            return new MatchingSelector(kind, list);
        };

    /// <summary>Factory for :has: reads its relative selector list (leading combinator allowed).</summary>
    private static HasSelector HasFactory(CssScanner scanner, int depth, DiagnosticBag? bag, string source)
    {
        SelectorListReader.ExpectParen(scanner, ":has");
        var chains = new SelectorListReader(scanner, depth + 1, bag, source).ReadHasList();
        SelectorListReader.ExpectCloseParen(scanner);
        return new HasSelector(chains);
    }
}
