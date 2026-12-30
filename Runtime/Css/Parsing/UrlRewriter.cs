#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HtmlUi.Css;

/// <summary>Replaces the addresses in url(...), so that a value keeps its meaning outside its stylesheet.</summary>
internal static class UrlRewriter
{
    /// <summary>Rewrites every url(...) in a sheet — rules, keyframes and font sources — leaving unchanged declarations shared.</summary>
    public static Stylesheet Rewrite(Stylesheet sheet, Func<string, string> resolve) => sheet with
    {
        Rules = [.. sheet.Rules.Select(rule => rule with { Declarations = Rewrite(rule.Declarations, resolve) })],
        Keyframes = sheet.Keyframes.ToDictionary(static named => named.Key, named => Rewrite(named.Value, resolve)),
        FontFaces = [.. sheet.FontFaces.Select(font => font with { Sources = [.. font.Sources.Select(source => Rewrite(source, resolve))] })],
    };

    /// <summary>Rewrites the values of one declaration list; declarations without a url keep their instance.</summary>
    public static IReadOnlyList<Declaration> Rewrite(IReadOnlyList<Declaration> declarations, Func<string, string> resolve)
        => [.. declarations.Select(declaration => Rewrite(declaration.Value, resolve) is var value && ReferenceEquals(value, declaration.Value) ? declaration : declaration with { Value = value })];

    /// <summary>Rewrites the url(...)s inside every frame of one @keyframes rule.</summary>
    private static KeyframesRule Rewrite(KeyframesRule keyframes, Func<string, string> resolve)
        => keyframes with { Frames = [.. keyframes.Frames.Select(frame => frame with { Declarations = Rewrite(frame.Declarations, resolve) })] };

    private static FontSource Rewrite(FontSource source, Func<string, string> resolve) => source.Path == null ? source : source with { Path = resolve(source.Path) };

    /// <summary>Rewrites one value text; returns the same string instance when it contains no url(...).</summary>
    private static string Rewrite(string value, Func<string, string> resolve)
    {
        StringBuilder? result = null;
        int copied = 0;
        while (UrlFunction.Find(value, copied) is { } url)
        {
            result ??= new StringBuilder();
            result.Append(value, copied, url.Start - copied);
            // An empty address stays empty: resolving it would turn url() into the page itself,
            // and the page would later be read as an image. The image parser refuses it instead.
            if (url.Address.Length == 0) result.Append(value, url.Start, url.End - url.Start);
            else result.Append(UrlFunction.Write(resolve(url.Address)));
            copied = url.End;
        }
        return result == null ? value : result.Append(value, copied, value.Length - copied).ToString();
    }
}
