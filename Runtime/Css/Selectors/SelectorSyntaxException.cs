#nullable enable
namespace HtmlUi.Css;

/// <summary>One selector syntax problem with its place, thrown inside the readers only.</summary>
internal sealed class SelectorSyntaxException : System.Exception
{
    /// <summary>What to write instead.</summary>
    internal string Hint { get; }

    /// <summary>1-based line of the problem.</summary>
    internal int Line { get; }

    /// <summary>1-based column of the problem.</summary>
    internal int Column { get; }

    /// <summary>Builds the error with its place; read by the caller to turn it into a diagnostic.</summary>
    internal SelectorSyntaxException(string message, string hint, int line, int column) : base(message)
    {
        Hint = hint;
        Line = line;
        Column = column;
    }

    /// <summary>Creates the same error at the scanner's current position.</summary>
    internal static SelectorSyntaxException At(CssScanner scanner, string message, string hint)
        => new(message, hint, scanner.Line, scanner.Col);
}
