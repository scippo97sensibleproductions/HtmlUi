#nullable enable
using System;

namespace HtmlUi.Css;

/// <summary>One selector syntax problem with its place, thrown inside the readers only.</summary>
public sealed class SelectorSyntaxException : Exception
{
    /// <summary>What to write instead.</summary>
    public string Hint { get; internal set; } = "";

    /// <summary>1-based line of the problem.</summary>
    public int Line { get; internal set; }

    /// <summary>1-based column of the problem.</summary>
    public int Column { get; internal set; }

    /// <summary>Creates an empty syntax error.</summary>
    public SelectorSyntaxException()
    {
    }

    /// <summary>Creates a syntax error with a message.</summary>
    public SelectorSyntaxException(string message) : base(message)
    {
    }

    /// <summary>Creates a syntax error with a message and an inner exception.</summary>
    public SelectorSyntaxException(string message, Exception innerException) : base(message, innerException)
    {
        ArgumentNullException.ThrowIfNull(innerException);
    }

    /// <summary>Builds the error with its place; read by the caller to turn it into a diagnostic.</summary>
    public SelectorSyntaxException(string message, string hint, int line, int column) : base(message)
    {
        Hint = hint;
        Line = line;
        Column = column;
    }

    /// <summary>Creates the same error at the scanner's current position.</summary>
    internal static SelectorSyntaxException At(CssScanner scanner, string message, string hint)
        => new(message, hint, scanner.Line, scanner.Col);
}
