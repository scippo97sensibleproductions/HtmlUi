#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Parses CSS text into a Stylesheet; unknown content becomes diagnostics, never exceptions.</summary>
public static class CssParser
{
    /// <summary>
    /// Parses a stylesheet; firstLine lets fragments keep absolute line numbers. resolveUrl turns the addresses in
    /// url(...), which are relative to the stylesheet, into ones that are valid everywhere.
    /// </summary>
    public static Stylesheet Parse(string css, string source, int firstLine, DiagnosticBag diagnostics, Func<string, string>? resolveUrl = null)
    {
        var scanner = new CssScanner(css, firstLine);
        var sheet = new StylesheetReader(scanner, source, diagnostics).Read();
        if (scanner.OpenComment is { } comment)
            CssReports.SyntaxError(diagnostics, source, "the comment never ends, so the rest is missing", "write */ where it ends", comment.Line, comment.Col);
        return resolveUrl == null ? sheet : UrlRewriter.Rewrite(sheet, resolveUrl);
    }

    /// <summary>Parses the content of a style attribute.</summary>
    internal static IReadOnlyList<Declaration> ParseDeclarations(string text, string source, int line, DiagnosticBag diagnostics, Func<string, string>? resolveUrl)
    {
        var declarations = new DeclarationReader(new CssScanner(text, line), source, diagnostics).ReadBlock(line, 1, endsWithText: true);
        return resolveUrl == null ? declarations : UrlRewriter.Rewrite(declarations, resolveUrl);
    }
}
