#nullable enable
using System;

namespace HtmlUi.Engine;

/// <summary>Turns references inside a file into paths from the root of the pages.</summary>
internal static class PageAddress
{
    /// <summary>Addresses with a scheme, such as runtime: or https:, stay as they are, and so do ones the loader refuses: reading them fails with a message.</summary>
    public static string Resolve(IResourceLoader loader, string basePath, string reference)
    {
        // An empty reference names nothing; resolving it to the base document would read the page as its own image or font.
        if (reference.Length == 0) return reference;
        if (Uri.TryCreate(reference, UriKind.Absolute, out _) && reference.Contains(':', StringComparison.Ordinal)) return reference;
        // A loader whose Resolve throws (any exception type) is a refused reference, never a crash during load or layout.
        try { return loader.Resolve(basePath, reference) ?? reference; }
        // A loader whose Resolve throws (any exception type) is a refused reference, never a crash (control-flow exceptions excluded).
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException) { return reference; }
    }
}
