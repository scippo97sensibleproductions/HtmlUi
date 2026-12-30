using System.Collections.Generic;
using HtmlUi.Css;
using NUnit.Framework;

namespace HtmlUi.Tests.Css;

internal sealed class StyleTextReaderTests
{
    /// <summary>Item texts with their depths, plus whether brackets/strings balanced.</summary>
    private static string Items(string text, out bool isBalanced)
    {
        var items = new List<string>();
        var reader = new StyleTextReader(text);
        while (reader.MoveNext()) items.Add(text[reader.Index..reader.End] + reader.Depth);
        isBalanced = reader.IsBalanced;
        return string.Join(" ", items);
    }

    /// <summary>Strings, comments and escapes are single items; depth counts open brackets.</summary>
    [TestCase("a(b)", "a0 (0 b1 )0", true)]
    [TestCase("'x)'b", "'x)'0 b0", true)]
    [TestCase("'a\\'b'c", "'a\\'b'0 c0", true)]
    [TestCase("/*)*/a", "/*)*/0 a0", true)]
    [TestCase("\\)a", "\\)0 a0", true)]
    [TestCase("([)", "(0 [1 )1", false)]
    [TestCase(")a", ")0 a0", false)]
    [TestCase("'a", "'a0", false)]
    [TestCase("/*a", "/*a0", true)]
    [TestCase("\\", "\\0", true)]
    [TestCase("/", "/0", true)]
    public void StepsOverStringsCommentsAndEscapes(string text, string items, bool balanced)
    {
        Assert.AreEqual(items, Items(text, out bool isBalanced));
        Assert.AreEqual(balanced, isBalanced);
    }

    /// <summary>An unterminated string ends at the line break (CSS rule).</summary>
    [Test] public void AnUnclosedStringEndsBeforeTheLineBreak() => Assert.AreEqual("'a0 \n0 b0", Items("'a\nb", out _));

    /// <summary>An escaped CRLF inside a string stays inside it.</summary>
    [Test] public void AnEscapedLineBreakBelongsToTheString() => Assert.AreEqual("'a\\\r\nb'0", Items("'a\\\r\nb'", out _));
}
