#nullable enable
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Reads one complex selector: compounds joined by combinators.</summary>
internal sealed class ComplexSelectorReader(CssScanner s, int depth, int maxCompounds, DiagnosticBag? bag = null, string source = "")
{
    /// <summary>Set for a :has argument: the combinator that joins the scope element to the first compound.</summary>
    internal Combinator? Anchor { get; init; }

    /// <summary>Reads compounds until a comma, closing paren or end of input.</summary>
    internal ComplexSelector Read()
    {
        var compounds = new List<CompoundSelector>();
        var links = new List<Combinator>();
        PseudoElement pe = PseudoElement.None;
        var pending = Combinator.Descendant;
        s.SkipWsAndComments();
        if (Anchor is { } anchor)
        {
            compounds.Add(new CompoundSelector([new ScopeSelector()]));
            links.Add(Combinator.Descendant);
            pending = anchor;
        }
        int own = compounds.Count;
        while (true)
        {
            s.SkipWsAndComments();
            if (s.Eof || s.Cur == ')' || s.Cur == ',') break;
            if (compounds.Count > own)
            {
                pending = Combinator.Descendant;
                if (s.Cur is '>' or '+' or '~')
                {
                    pending = s.Cur switch { '>' => Combinator.Child, '+' => Combinator.Adjacent, _ => Combinator.Sibling };
                    s.Advance();
                    s.SkipWsAndComments();
                    if (s.Eof || s.Cur == ')' || s.Cur == ',') throw At("missing selector after combinator", "the combinator needs a selector after it");
                }
            }
            else if (s.Cur is '>' or '+' or '~')
            {
                throw At("selector cannot start with a combinator", "remove the leading combinator");
            }
            if (compounds.Count >= maxCompounds) throw At("selector too long", "split the selector into shorter chains");
            var (compound, foundPe) = new CompoundSelectorReader(s, depth, bag, source).Read();
            if (foundPe != PseudoElement.None)
            {
                if (pe != PseudoElement.None) throw At("duplicate pseudo-element", "use only one of ::before or ::after");
                pe = foundPe;
                s.SkipWsAndComments();
                if (!s.Eof && s.Cur != ')' && s.Cur != ',') throw At("pseudo-element must come last", "nothing may follow ::before or ::after");
            }
            compounds.Add(compound);
            links.Add(pending);
            if (s.Eof || s.Cur == ')' || s.Cur == ',') break;
            if (s.Cur is '>' or '+' or '~') continue;
            bool hadWs = s.SkipWsAndComments();
            if (s.Eof || s.Cur == ')' || s.Cur == ',') break;
            if (s.Cur is '>' or '+' or '~') continue;
            if (!hadWs) break;
        }
        if (compounds.Count == own) throw At("empty selector", "write a selector such as div, .class or #id");
        return new ComplexSelector(compounds.ToArray(), links.ToArray(), pe);
    }

    /// <summary>Builds a syntax error at the current position.</summary>
    private SelectorSyntaxException At(string message, string hint)
        => SelectorSyntaxException.At(s, message, hint);
}
