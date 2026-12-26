#nullable enable
using System.Linq;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>
/// A property that sets several longhands. It is only ever applied to a style with initial values, so parts the
/// author left out are reset, as CSS demands. The cascade then takes each longhand from that style.
/// </summary>
internal abstract class ShorthandHandler : PropertyHandler
{
    /// <summary>The longhands this shorthand sets, in CSS order.</summary>
    public LonghandHandler[] Longhands { get; }

    /// <summary>Derives Affects (union) and Inherited (all) from the longhands.</summary>
    protected ShorthandHandler(string name, params LonghandHandler[] longhands) : base(name)
    {
        Longhands = longhands;
        Affects = longhands.Aggregate(DirtyFlags.None, static (all, l) => all | l.Affects);
        Inherited = longhands.All(static l => l.Inherited);
    }

    /// <summary>Animatable when at least one of its longhands is.</summary>
    public override bool IsAnimatable => Longhands.Any(static l => l.IsAnimatable);
}
