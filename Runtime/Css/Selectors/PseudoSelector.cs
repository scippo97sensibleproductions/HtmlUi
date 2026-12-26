#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>One compiled selector with its packed (a,b,c) specificity and pseudo-element target.</summary>
public sealed class PseudoSelector
{
    internal PseudoSelector(ComplexSelector inner) => Inner = inner;

    /// <summary>The compiled chain behind this public view.</summary>
    internal ComplexSelector Inner { get; }

    /// <summary>Specificity packed as a*65536 + b*256 + c.</summary>
    public int Specificity { get; internal set; }

    /// <summary>Which pseudo-element this selector addresses.</summary>
    public PseudoElement PseudoElement { get; internal set; }

    /// <summary>Tests this single selector against the element.</summary>
    public bool Matches(Element element)
        => SelectorMatcher.Matches(Inner, element, null);
}
