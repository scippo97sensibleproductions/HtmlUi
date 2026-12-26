#nullable enable
using System.Collections.Generic;
using HtmlUi.Dom;
using UnityEngine;

namespace HtmlUi.Unity;

/// <summary>Writes each diagnostic to the Console once.</summary>
internal sealed class HtmlUiConsoleReporter
{
    /// <summary>Diagnostics already shown, so each is logged once.</summary>
    private readonly HashSet<string> reported = new();
    private int seenCount;

    /// <summary>Reports new diagnostics from a bag; cheap when the count is unchanged.</summary>
    public void Poll(DiagnosticBag bag)
    {
        if (bag?.Items == null) return;
        int count = bag.Items.Count;
        if (count == seenCount) return;
        seenCount = count;
        for (int i = 0; i < count; i++) TryReport(bag.Items[i]);
    }

    /// <summary>Reports one diagnostic immediately, e.g. an image load failure.</summary>
    public void Report(Diagnostic diagnostic) => TryReport(diagnostic);

    /// <summary>Forgets every reported diagnostic, e.g. before a reload.</summary>
    public void Clear()
    {
        reported.Clear();
        seenCount = 0;
    }

    /// <summary>Logs a diagnostic once, at the severity it carries.</summary>
    private void TryReport(Diagnostic diagnostic)
    {
        if (diagnostic == null) return;
        string text = diagnostic.ToString();
        if (!reported.Add(text)) return;
        if (diagnostic.Severity == DiagnosticSeverity.Error) Debug.LogError(text);
        else if (diagnostic.Severity == DiagnosticSeverity.Warning) Debug.LogWarning(text);
        else Debug.Log(text);
    }
}
