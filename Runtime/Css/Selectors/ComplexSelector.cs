#nullable enable
namespace HtmlUi.Css;

/// <summary>A chain of compounds joined by combinators, matched right to left.</summary>
internal sealed class ComplexSelector
{
    /// <summary>Compounds left to right; the last one is tested against the candidate element.</summary>
    internal CompoundSelector[] Compounds { get; }

    /// <summary>Links[i] joins compound i-1 to compound i; Links[0] is unused. In a :has argument compound 0 is the scope.</summary>
    internal Combinator[] Links { get; }

    /// <summary>Which pseudo-element (::before/::after) this chain addresses, if any.</summary>
    internal PseudoElement PseudoElement { get; }

    /// <summary>Packed specificity of the whole chain, pseudo-element counted as a type.</summary>
    internal int Specificity { get; }

    /// <summary>True when any compound contains :has.</summary>
    internal bool HasHas { get; }

    /// <summary>Sums specificity and the has-flag over the compounds (plus the pseudo-element).</summary>
    internal ComplexSelector(CompoundSelector[] compounds, Combinator[] links, PseudoElement pseudoElement)
    {
        Compounds = compounds;
        Links = links;
        PseudoElement = pseudoElement;
        int spec = pseudoElement == PseudoElement.None ? 0 : Css.Specificity.Tag;
        bool has = false;
        for (int i = 0; i < compounds.Length; i++)
        {
            spec = Css.Specificity.Add(spec, compounds[i].Specificity);
            has |= compounds[i].HasHas;
        }
        Specificity = spec;
        HasHas = has;
    }
}
