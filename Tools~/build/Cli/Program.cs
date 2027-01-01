#nullable enable
using System;
using System.IO;
using System.Threading.Tasks;

namespace HtmlUi.Cli;

/// <summary>Entry point of the htmlui command-line tool.</summary>
internal static class Program
{
    /// <summary>Resolves a page argument against the current folder and the root folder.</summary>
    internal static string PageRelativePath(string cwd, string pageArg, string rootArg, out string rootFull)
    {
        string pagePath = Path.IsPathRooted(pageArg)
            ? Path.GetFullPath(pageArg)
            : Path.GetFullPath(Path.Combine(cwd, pageArg));
        rootFull = !string.IsNullOrEmpty(rootArg)
            ? Path.GetFullPath(rootArg, cwd)
            : DefaultRoot(pagePath, cwd);
        if (!IsUnderRoot(rootFull, pagePath) && !string.IsNullOrEmpty(rootArg))
        {
            string underRoot = Path.GetFullPath(Path.Combine(rootFull, pageArg));
            if (IsUnderRoot(rootFull, underRoot)) pagePath = underRoot;
        }
        return Path.GetRelativePath(rootFull, pagePath).Replace('\\', '/');
    }

    /// <summary>
    /// The root folder when --root is not given: the enclosing ui folder when the page lives under one
    /// (the StreamingAssets/ui layout, where pages in subfolders share ../shared stylesheets),
    /// otherwise the page's own folder.
    /// </summary>
    private static string DefaultRoot(string pageFullPath, string cwd)
    {
        string dir = Path.GetDirectoryName(pageFullPath) ?? cwd;
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        for (string? current = dir; current != null; current = Path.GetDirectoryName(current))
        {
            if (string.Equals(Path.GetFileName(current), "ui", comparison)) return current;
            if (current == Path.GetPathRoot(current)) break;
        }
        return dir;
    }

    /// <summary>Checks whether a full path stays at or below the root folder.</summary>
    internal static bool IsUnderRoot(string rootFull, string candidate)
    {
        string root = rootFull.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        // Same rule as PathMapping.IsInsideRoot: case-insensitive on Windows, ordinal elsewhere.
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return candidate.Equals(root, comparison)
            || candidate.StartsWith(root + Path.DirectorySeparatorChar, comparison);
    }

    /// <summary>Prints usage on a bad command line, otherwise dispatches to the requested command.</summary>
#pragma warning disable CS8892 // The test build compiles this file too; its Runner.Main is the entry point there.
#if HTMLUI_TESTS
    internal static async Task<int> Main(string[] args)
#else
    public static async Task<int> Main(string[] args)
#endif
#pragma warning restore CS8892
    {
        if (!CommandLine.TryParse(args, out var line))
        {
            await Console.Error.WriteLineAsync(CommandLine.UsageText).ConfigureAwait(false);
            return CommandLine.UsageExitCode;
        }
        if (line.Command == "render") return await RenderCommand.RunAsync(line).ConfigureAwait(false);
        if (line.Command == "texts") return TextsCommand.Run(line);
        if (line.Command == "reference") return ReferenceCommand.Run(line);
        if (line.Command == "diff") return DiffCommand.Run(line);
        if (line.Command == "inspect") return InspectCommand.Run(line);
        if (line.Command == "watch") return await WatchCommand.RunAsync(line).ConfigureAwait(false);
        return CheckCommand.Run(line);
    }
}