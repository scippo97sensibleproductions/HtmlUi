#nullable enable
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Reads comma-separated selector lists, strict or forgiving, and :has argument lists.</summary>
internal sealed class SelectorListReader(CssScanner s, int depth, DiagnosticBag? bag = null, string source = "")
{
    private const int MaxCompounds = 256;

    /// <summary>Reads one list; forgiving lists drop bad items with a warning and skip ahead.</summary>
    internal SelectorList ReadList(bool forgiving, bool strictEmpty = false)
    {
        var items = new List<ComplexSelector>();
        s.SkipWsAndComments();
        while (true)
        {
            s.SkipWsAndComments();
            if (s.Eof || s.Cur == ')')
            {
                if (strictEmpty && items.Count == 0) throw At("empty selector in list", "write a selector inside the pseudo-class");
                break;
            }
            if (s.Cur == ',')
            {
                if (forgiving) { s.Advance(); continue; }
                throw At("empty selector in list", "write a selector after the comma");
            }
            ComplexSelector? sel;
            try
            {
                sel = new ComplexSelectorReader(s, depth, MaxCompounds, bag, source).Read();
            }
            catch (SelectorSyntaxException ex)
            {
                if (!forgiving) throw;
                CssReports.SelectorWarning(bag, source, ex.Message, ex.Hint, ex.Line, ex.Column);
                s.ConsumeUntil(",)");
                sel = null;
            }
            if (sel != null) items.Add(sel);
            s.SkipWsAndComments();
            if (!s.Eof && s.Cur == ',')
            {
                s.Advance();
                s.SkipWsAndComments();
                if (s.Eof || s.Cur == ')' || s.Cur == ',')
                {
                    if (!forgiving) throw At("empty selector in list", "write a selector after the comma");
                }
                continue;
            }
            break;
        }
        return SelectorListFactory.Build(items);
    }

    /// <summary>Reads :has arguments as :scope-anchored complex selectors.</summary>
    internal ComplexSelector[] ReadHasList()
    {
        var items = new List<ComplexSelector>();
        s.SkipWsAndComments();
        while (true)
        {
            s.SkipWsAndComments();
            if (s.Eof) throw At("unclosed :has", "close the :has argument");
            if (s.Cur == ')') break;
            var anchor = Combinator.Descendant;
            if (s.Cur == '>') { s.Advance(); anchor = Combinator.Child; }
            else if (s.Cur == '+') { s.Advance(); anchor = Combinator.Adjacent; }
            else if (s.Cur == '~') { s.Advance(); anchor = Combinator.Sibling; }
            s.SkipWsAndComments();
            if (s.Eof || s.Cur == ')' || s.Cur == ',') throw At("missing selector in :has", "write a selector after the combinator");
            var reader = new ComplexSelectorReader(s, depth, MaxCompounds, bag, source) { Anchor = anchor };
            var item = reader.Read();
            if (item.HasHas) throw At(":has inside :has is not supported", "write a flat :has argument");
            items.Add(item);
            s.SkipWsAndComments();
            if (!s.Eof && s.Cur == ',') { s.Advance(); continue; }
            break;
        }
        if (items.Count == 0) throw At("empty :has", "write a selector inside :has(...)");
        return items.ToArray();
    }

    /// <summary>Builds a syntax error at the current position.</summary>
    private SelectorSyntaxException At(string message, string hint)
        => SelectorSyntaxException.At(s, message, hint);

    /// <summary>Consumes the '(' after a functional pseudo-class name.</summary>
    internal static void ExpectParen(CssScanner s, string name)
    {
        s.SkipWsAndComments();
        if (s.Eof || s.Cur != '(') throw SelectorSyntaxException.At(s, "missing ( after " + name, "write " + name + "(...)");
        s.Advance();
    }

    /// <summary>Consumes the closing ')' of a functional pseudo-class.</summary>
    internal static void ExpectCloseParen(CssScanner s)
    {
        s.SkipWsAndComments();
        if (s.Eof || s.Cur != ')') throw SelectorSyntaxException.At(s, "missing )", "close the pseudo-class argument");
        s.Advance();
    }
}
