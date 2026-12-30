#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Reads one compound selector: a run of simple selectors with no combinator between them.</summary>
internal sealed class CompoundSelectorReader(CssScanner s, int depth, DiagnosticBag? bag = null, string source = "")
{
    private const int MaxNest = 32;

    // Tag and pseudo names are ASCII keywords; fold A-Z by hand so the stored name never depends on the locale (CA1308).
    private static string ToLowerAscii(string value)
    {
        bool hasUpper = false;
        foreach (char c in value)
            if (c >= 'A' && c <= 'Z') { hasUpper = true; break; }
        if (!hasUpper) return value;
        var chars = value.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            if (chars[i] >= 'A' && chars[i] <= 'Z') chars[i] = (char)(chars[i] + ('a' - 'A'));
        return new string(chars);
    }

    /// <summary>Reads the compound and the pseudo-element it ends with, if any.</summary>
    internal (CompoundSelector Compound, PseudoElement PseudoElement) Read()
    {
        var parts = new List<SimpleSelector>();
        var pe = PseudoElement.None;
        bool seenPart = false;
        while (!s.Eof)
        {
            char c = s.Cur;
            if (c == '*')
            {
                if (parts.Count > 0) throw At("misplaced universal selector", "write * first in the compound");
                s.Advance();
                parts.Add(new UniversalSelector());
                seenPart = true;
                continue;
            }
            if (c == '.') { s.Advance(); string n = ReadIdentRequired("class name"); parts.Add(new ClassSelector(n)); seenPart = true; continue; }
            if (c == '#') { s.Advance(); string n = ReadIdentRequired("id"); parts.Add(new IdSelector(n)); seenPart = true; continue; }
            if (c == '[') { parts.Add(AttributeSelectorReader.Read(s)); seenPart = true; continue; }
            if (c == ':')
            {
                s.Advance();
                bool dbl = false;
                if (!s.Eof && s.Cur == ':') { dbl = true; s.Advance(); }
                string name = ToLowerAscii(ReadIdentRequired("pseudo-class name"));
                if (dbl || name is "before" or "after" or "first-line" or "first-letter")
                {
                    if (name == "before") pe = PseudoElement.Before;
                    else if (name == "after") pe = PseudoElement.After;
                    else if (name == "picker-icon") pe = PseudoElement.PickerIcon;
                    else if (name == "picker") pe = ReadPicker();
                    else throw At("unsupported pseudo-element ::" + name, "only ::before, ::after, ::picker(select) and ::picker-icon are supported");
                    break;
                }
                if (name == "scope" && depth > 0) { parts.Add(new ScopeSelector()); seenPart = true; continue; }
                if (!PseudoClasses.TryGet(name, out var def))
                {
                    throw At("unknown pseudo-class :" + name, PseudoClasses.UnknownNameHint(name));
                }
                if (depth >= MaxNest) throw At("pseudo-class nested too deep", "flatten the selector");
                var part = def.Factory(s, depth, bag, source);
                parts.Add(part);
                seenPart = true;
                continue;
            }
            if (IsIdentStart(c))
            {
                if (seenPart) throw At("type selector must come first", "move the type selector to the front of the compound");
                string tag = ToLowerAscii(s.ReadIdent());
                if (tag.Length == 0) throw At("expected a selector", "write a selector such as div, .class or #id");
                parts.Add(new TagSelector(tag));
                seenPart = true;
                continue;
            }
            break;
        }
        if (parts.Count == 0 && pe == PseudoElement.None) throw At("expected a selector", "write a selector such as div, .class or #id");
        return (new CompoundSelector(parts.ToArray()), pe);
    }

    /// <summary>The list of a dropdown is the only picker there is.</summary>
    private PseudoElement ReadPicker()
    {
        SelectorListReader.ExpectParen(s, "::picker");
        s.SkipWsAndComments();
        if (!s.ReadIdent().Equals("select", StringComparison.OrdinalIgnoreCase)) throw At("unknown ::picker()", "write ::picker(select)");
        SelectorListReader.ExpectCloseParen(s);
        return PseudoElement.Picker;
    }

    /// <summary>Reads a required identifier or throws a pointed error naming what was expected.</summary>
    private string ReadIdentRequired(string what)
    {
        string n = s.ReadIdent();
        if (n.Length == 0) throw At("missing " + what, "write a " + what + " after the symbol");
        return n;
    }

    /// <summary>Builds a syntax error at the current position.</summary>
    private SelectorSyntaxException At(string message, string hint)
        => SelectorSyntaxException.At(s, message, hint);

    /// <summary>True when a character can start a type selector.</summary>
    private static bool IsIdentStart(char c)
        => char.IsLetter(c) || c is '_' or '-' || c >= 128 || c == '\\';
}
