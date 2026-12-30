#nullable enable

namespace HtmlUi.Dom;

/// <summary>
/// One problem found in page content, with where it happened. A diagnostic is the package's only way of
/// reporting a page mistake: unknown tags, bad CSS, missing files and damaged fonts all become one of these
/// instead of an exception, so the engine can keep showing the rest of the page. <see cref="Code"/> is the
/// stable machine-readable part (for example <c>CSS010</c>); see the guide's message table for what each code means.
/// </summary>
public sealed record Diagnostic
{
    /// <summary>How serious the problem is. An <see cref="DiagnosticSeverity.Error"/> fails a page check.</summary>
    public DiagnosticSeverity Severity { get; init; }

    /// <summary>Stable code such as <c>HTML004</c> or <c>TEXT002</c>, safe to match on in tests and tooling.</summary>
    public string Code { get; init; } = "";

    /// <summary>What went wrong, in the words shown to a page author.</summary>
    public string Message { get; init; } = "";

    /// <summary>What to write instead; empty when there is no useful suggestion.</summary>
    public string Hint { get; init; } = "";

    /// <summary>Name of the file the problem is in, as the loader addressed it.</summary>
    public string Source { get; init; } = "";

    /// <summary>1-based line inside <see cref="Source"/>, or 0 when the problem has no place in a file.</summary>
    public int Line { get; init; }

    /// <summary>1-based column inside <see cref="Source"/>, or 0 when unknown.</summary>
    public int Column { get; init; }

    /// <summary>Formats as file(line,col): severity CODE: message plus the hint, for logs and the CLI check.</summary>
    public override string ToString()
    {
        string text = $"{Source}({Line},{Column}): {LowerSeverityWord(Severity)} {Code}: {Message}";
        return Hint.Length > 0 ? text + " Hint: " + Hint : text;
    }

    // Enum names are ASCII; fold A-Z to a-z by hand so the output never depends on the locale (CA1308).
    private static string LowerSeverityWord(DiagnosticSeverity severity)
    {
        string name = severity.ToString();
        var chars = name.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            if (chars[i] >= 'A' && chars[i] <= 'Z') chars[i] = (char)(chars[i] + ('a' - 'A'));
        return new string(chars);
    }
}