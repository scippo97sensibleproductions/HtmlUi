#nullable enable
namespace HtmlUi.Css;

/// <summary>Reads a whole shorthand value into a style that holds initial values.</summary>
internal delegate bool ShorthandParser(ComputedStyle target, string value, in ValueContext context);

/// <summary>A shorthand with a grammar of its own, such as font or flex.</summary>
internal sealed class CustomShorthand(string name, ShorthandParser parse, params LonghandHandler[] longhands) : ShorthandHandler(name, longhands)
{
    /// <summary>Delegates to the custom grammar function.</summary>
    public override bool TryApply(ComputedStyle target, string value, in ValueContext context) => parse(target, value, context);
}
