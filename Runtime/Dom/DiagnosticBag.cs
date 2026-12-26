#nullable enable

using System.Collections.Generic;

namespace HtmlUi.Dom;

/// <summary>Bounded collection of diagnostics; overflow is counted instead of stored.</summary>
public sealed class DiagnosticBag
{
    /// <summary>Maximum stored items; one slot is reserved for the truncation notice.</summary>
    public const int MaxItems = 1000;

    private readonly List<Diagnostic> items = [];
    private bool droppedError;

    /// <summary>The diagnostics kept so far, in the order they were reported.</summary>
    public IReadOnlyList<Diagnostic> Items => items;

    /// <summary>Number of diagnostics that were not stored because the bag was full.</summary>
    public int Dropped { get; private set; }

    /// <summary>True when any stored or dropped diagnostic has error severity.</summary>
    public bool HasErrors
    {
        get
        {
            if (droppedError) return true;
            foreach (Diagnostic item in items)
                if (item.Severity == DiagnosticSeverity.Error) return true;
            return false;
        }
    }

    /// <summary>Adds a ready-made diagnostic.</summary>
    public void Add(Diagnostic diagnostic)
    {
        if (diagnostic == null) return;
        Store(diagnostic);
    }

    /// <summary>Adds a warning with location, the common parse-time case.</summary>
    public void Warn(string code, string message, string hint, string source, int line, int column) =>
        Store(new Diagnostic { Severity = DiagnosticSeverity.Warning, Code = code, Message = message, Hint = hint, Source = source, Line = line, Column = column });

    /// <summary>Adds an error with location; errors fail a page check.</summary>
    public void Error(string code, string message, string hint, string source, int line, int column) =>
        Store(new Diagnostic { Severity = DiagnosticSeverity.Error, Code = code, Message = message, Hint = hint, Source = source, Line = line, Column = column });

    /// <summary>Drops everything, e.g. before a reload.</summary>
    public void Clear()
    {
        items.Clear();
        Dropped = 0;
        droppedError = false;
    }

    /// <summary>Stores a diagnostic, or counts it as dropped once the bag is full.</summary>
    /// <remarks>
    /// The bound exists so that a page with thousands of mistakes cannot grow memory without limit.
    /// One slot is always kept free for the "too many problems" notice, and an error dropped this way
    /// still sets <see cref="HasErrors"/>, so a truncated bag never looks clean.
    /// </remarks>
    private void Store(Diagnostic diagnostic)
    {
        if (items.Count < MaxItems - 1)
        {
            items.Add(diagnostic);
            return;
        }
        Dropped++;
        if (diagnostic.Severity == DiagnosticSeverity.Error) droppedError = true;
        if (Dropped == 1)
            items.Add(new Diagnostic { Severity = DiagnosticSeverity.Warning, Code = "", Message = "Too many problems; the rest is not listed.", Hint = "", Source = diagnostic.Source, Line = diagnostic.Line, Column = diagnostic.Column });
    }
}