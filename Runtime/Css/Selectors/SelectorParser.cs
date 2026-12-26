#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Parses selector text; unsupported selectors become diagnostics and match nothing.</summary>
public static class SelectorParser
{
    /// <summary>Parses a comma-separated selector list.</summary>
    public static SelectorList Parse(string selector, string source, int line, DiagnosticBag diagnostics)
        => ParseAt(selector, source, line, 1, diagnostics);

    /// <summary>Parses starting at a known line and column, so diagnostics land on the selector.</summary>
    internal static SelectorList ParseAt(string selector, string source, int line, int col, DiagnosticBag diagnostics)
    {
        var scanner = new CssScanner(selector ?? "", line, col);
        try
        {
            scanner.SkipWsAndComments();
            if (scanner.Eof) throw SelectorSyntaxException.At(scanner, "empty selector", "write a selector such as div, .class or #id");
            var list = new SelectorListReader(scanner, 0, diagnostics, source ?? "").ReadList(false);
            scanner.SkipWsAndComments();
            if (!scanner.Eof) throw SelectorSyntaxException.At(scanner, "unexpected text after selector", "remove the trailing text");
            return list;
        }
        catch (SelectorSyntaxException ex)
        {
            diagnostics?.Error(CssReports.BadSelectorCode, ex.Message, ex.Hint, source ?? "", ex.Line, ex.Column);
            return SelectorList.Empty();
        }
    }
}
