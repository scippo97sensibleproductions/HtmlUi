#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Dom;

/// <summary>First-seen id lines of one parse; reports repeats within the parse or against the live document.</summary>
internal sealed class DuplicateIds
{
    private readonly ElementIdIndex index;

    /// <summary>First-seen source line per id in this parse.</summary>
    private readonly Dictionary<string, int> firstLines = new(StringComparer.Ordinal);

    internal DuplicateIds(ElementIdIndex index) => this.index = index;

    /// <summary>Returns the first-seen line when the id repeats, or -1 for a fresh id.</summary>
    internal int Check(string id)
    {
        if (string.IsNullOrEmpty(id)) return -1;
        if (firstLines.TryGetValue(id, out int line)) return line;
        firstLines[id] = 0;
        return -1;
    }

    /// <summary>Records the line of a freshly accepted id.</summary>
    internal void Remember(string id, int line)
    {
        if (!string.IsNullOrEmpty(id)) firstLines[id] = line;
    }

    /// <summary>True when the live document already carries the id outside normal registration.</summary>
    internal bool ExistsInDocument(string id) => index.ContainsId(id);
}