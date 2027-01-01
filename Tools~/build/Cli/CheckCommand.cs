#nullable enable
using System;
using System.IO;
using HtmlUi.Dom;
using HtmlUi.Engine;

namespace HtmlUi.Cli;

/// <summary>Loads a page and reports its diagnostics so broken markup fails loudly.</summary>
internal static class CheckCommand
{
    /// <summary>Prints every diagnostic; 1 on errors, 2 with strict warnings, else 0.</summary>
    public static int Run(CommandLine line)
    {
        string cwd = Directory.GetCurrentDirectory();
        string pagePath = Program.PageRelativePath(cwd, line.Page, line.Root, out string root);
        var loader = new FolderLoader(root);
        UiPage page = UiPage.Load(pagePath, loader, new FolderImages(loader));
        if (line.States.HasAny && !line.States.Apply(page.Document, out string stateError))
        {
            Console.Error.WriteLine(stateError);
            return 1;
        }
        // Styles and their diagnostics are read only for what is shown, so every page
        // needs an update (at the default viewport, so @media evaluates) before reporting.
        page.SetViewport(1920, 1080);
        page.Update(0);
        if (line.Lints.Count > 0) LintChecks.Run(page, line.Lints, pagePath);
        return PrintDiagnostics(page.Diagnostics, line.Strict, line.Format);
    }

    /// <summary>Writes one line per diagnostic and returns the exit code for the severities seen.</summary>
    internal static int PrintDiagnostics(DiagnosticBag diagnostics, bool strict)
        => PrintDiagnostics(diagnostics, strict, "text", Console.Error);

    /// <summary>Writes diagnostics in the chosen format and returns the exit code for the severities seen.</summary>
    internal static int PrintDiagnostics(DiagnosticBag diagnostics, bool strict, string format)
        => PrintDiagnostics(diagnostics, strict, format, Console.Error);

    /// <summary>Writes diagnostics to a writer in the chosen format and returns the exit code for the severities seen.</summary>
    internal static int PrintDiagnostics(DiagnosticBag diagnostics, bool strict, string format, TextWriter output)
    {
        bool hasWarning = DiagnosticFormat.Write(diagnostics, format, output);
        if (diagnostics.HasErrors) return 1;
        if (strict && hasWarning) return 2;
        return 0;
    }
}