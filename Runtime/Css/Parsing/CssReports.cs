#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>
/// Single source of all CSS diagnostic codes and texts, so every reader reports a problem the same way.
/// Errors (syntax, bad selector, unknown property/value) fail a page check; warnings do not.
/// </summary>
internal static class CssReports
{
    internal const string Syntax = "CSS001";
    internal const string UnknownAtRule = "CSS002";
    internal const string BadSelectorCode = "CSS003";
    internal const string UnsupportedAtRule = "CSS004";
    internal const string UnknownPropertyCode = "CSS010";
    internal const string InvalidValueCode = "CSS011";
    internal const string PartlySupportedCode = "CSS014";

    /// <summary>CSS014: the value works in part; the hintophobic limit says which part is not drawn.</summary>
    internal static void PartlySupported(DiagnosticBag bag, string source, string property, string value, string limit, int line, int col)
        => bag.Warn(PartlySupportedCode, $"{property}: {value.Trim()} is only partly drawn", limit, source, line, col);

    /// <summary>CSS001: the CSS cannot be read here.</summary>
    internal static void SyntaxError(DiagnosticBag? bag, string source, string message, string hint, int line, int col)
        => bag?.Error(Syntax, message, hint, source, line, col);

    /// <summary>CSS002: an at-rule that does not exist.</summary>
    internal static void UnknownAt(DiagnosticBag? bag, string source, string name, int line, int col)
        => bag?.Error(UnknownAtRule, $"unknown at-rule @{name}", "use @media, @keyframes or @font-face", source, line, col);

    /// <summary>CSS004: a real at-rule this engine does not support.</summary>
    internal static void UnsupportedAt(DiagnosticBag? bag, string source, string name, string hint, int line, int col)
        => bag?.Warn(UnsupportedAtRule, $"at-rule @{name} is not supported", hint, source, line, col);

    /// <summary>CSS003 as an error: the selector is wrong, so its rule does not apply.</summary>
    internal static void BadSelector(DiagnosticBag? bag, string source, string message, string hint, int line, int col)
        => bag?.Error(BadSelectorCode, message, hint, source, line, col);

    /// <summary>CSS003 as a warning: something odd about the selector, but it still applies.</summary>
    internal static void SelectorWarning(DiagnosticBag? bag, string source, string message, string hint, int line, int col)
        => bag?.Warn(BadSelectorCode, message, hint, source, line, col);

    /// <summary>CSS010: the property does not exist or is not supported.</summary>
    internal static void UnknownProperty(DiagnosticBag? bag, string source, string name, string hint, int line, int col)
        => bag?.Error(UnknownPropertyCode, $"unknown property '{name}'", hint, source, line, col);

    /// <summary>CSS010 for a known-but-unsupported property; the hint names the replacement.</summary>
    internal static void UnsupportedProperty(DiagnosticBag? bag, string source, string name, string hint, int line, int col)
        => bag?.Error(UnknownPropertyCode, $"property '{name}' is not supported", hint, source, line, col);

    /// <summary>CSS011: the value does not fit the property; the hint lists what does.</summary>
    internal static void InvalidValue(DiagnosticBag? bag, string source, string name, string value, string hint, int line, int col)
        => bag?.Error(InvalidValueCode, $"invalid value '{value}' for '{name}'", hint, source, line, col);
}
