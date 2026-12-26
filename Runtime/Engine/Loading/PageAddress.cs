#nullable enable
using System;

namespace HtmlUi.Engine;

/// <summary>Turns references inside a file into paths from the root of the pages.</summary>
internal static class PageAddress
{
    /// <summary>Addresses with a scheme, such as runtime: or https:, stay as they are, and so do ones the loader refuses: reading them fails with a message.</summary>
    public static string Resolve(IResourceLoader loader, string basePath, string reference)
        => Uri.TryCreate(reference, UriKind.Absolute, out _) && reference.Contains(':') ? reference : loader.Resolve(basePath, reference) ?? reference;
}
