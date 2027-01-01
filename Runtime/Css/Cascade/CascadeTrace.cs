#nullable enable
using System.Collections.Generic;

namespace HtmlUi.Css;

/// <summary>What the cascade decided, per element, while tracing was on. Off by default; enabling it keeps snapshots, so it costs memory.</summary>
public sealed class CascadeTrace
{
    private readonly List<CascadeTraceEntry> entries = [];

    /// <summary>One snapshot per restyled box, in document order.</summary>
    public IReadOnlyList<CascadeTraceEntry> Entries => entries;

    internal void Add(CascadeTraceEntry entry) => entries.Add(entry);
}
