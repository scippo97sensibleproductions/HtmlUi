#nullable enable
using System;
using System.Diagnostics.CodeAnalysis;

namespace HtmlUi.Engine;

/// <summary>Addresses of pictures that the program supplies while it runs, such as runtime:portrait.</summary>
public static class RuntimeImage
{
    private const string Prefix = "runtime:";

    /// <summary>The name after runtime:, or false for the address of a file.</summary>
    public static bool TryGetName(string? address, [NotNullWhen(true)] out string? name)
    {
        name = address != null && address.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) ? address[Prefix.Length..] : null;
        return !string.IsNullOrEmpty(name);
    }
}
