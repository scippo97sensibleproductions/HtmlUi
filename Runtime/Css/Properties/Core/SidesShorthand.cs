#nullable enable
namespace HtmlUi.Css;

/// <summary>One to four values for top, right, bottom, left (or the corners clockwise); missing ones mirror the opposite side.</summary>
internal sealed class SidesShorthand(string name, LonghandHandler first, LonghandHandler second, LonghandHandler third, LonghandHandler fourth)
    : ShorthandHandler(name, first, second, third, fourth)
{
    /// <summary>One to four values, missing ones mirroring the opposite side (CSS rule).</summary>
    public override bool TryApply(ComputedStyle target, string value, in ValueContext context)
    {
        string[] parts = TopLevelSplit.Tokens(value);
        if (parts.Length is 0 or > 4) return false;
        string second = parts.Length > 1 ? parts[1] : parts[0];
        return Longhands[0].TryApply(target, parts[0], context)
            && Longhands[1].TryApply(target, second, context)
            && Longhands[2].TryApply(target, parts.Length > 2 ? parts[2] : parts[0], context)
            && Longhands[3].TryApply(target, parts.Length > 3 ? parts[3] : second, context);
    }
}
