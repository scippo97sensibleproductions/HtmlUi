#nullable enable
namespace HtmlUi.Css;

/// <summary>Values in any order, each taken by the first part that understands it and has none yet, as in border.</summary>
internal sealed class AnyOrderShorthand : ShorthandHandler
{
    private readonly PropertyHandler[] parts;

    /// <summary>A part may itself be a shorthand: the width of border goes to all four sides.</summary>
    public AnyOrderShorthand(string name, PropertyHandler[] parts, LonghandHandler[] longhands) : base(name, longhands) => this.parts = parts;

    /// <summary>Assigns each token to the first part that accepts it and is still unused.</summary>
    public override bool TryApply(ComputedStyle target, string value, in ValueContext context)
    {
        string[] tokens = TopLevelSplit.Tokens(value);
        if (tokens.Length == 0 || tokens.Length > parts.Length) return false;
        var taken = new bool[parts.Length];
        foreach (string token in tokens)
        {
            int part = 0;
            while (part < parts.Length && (taken[part] || !parts[part].TryApply(target, token, context))) part++;
            if (part == parts.Length) return false;
            taken[part] = true;
        }
        return true;
    }
}
