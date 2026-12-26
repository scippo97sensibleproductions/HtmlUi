#nullable enable
namespace HtmlUi.Css;

/// <summary>One or two values for two longhands; a single value counts for both.</summary>
internal sealed class PairShorthand(string name, LonghandHandler first, LonghandHandler second) : ShorthandHandler(name, first, second)
{
    /// <summary>One value sets both longhands; two values set them in order.</summary>
    public override bool TryApply(ComputedStyle target, string value, in ValueContext context)
    {
        string[] parts = TopLevelSplit.Tokens(value);
        return parts.Length is 1 or 2
            && Longhands[0].TryApply(target, parts[0], context)
            && Longhands[1].TryApply(target, parts[^1], context);
    }
}
