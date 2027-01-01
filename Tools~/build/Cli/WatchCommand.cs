#nullable enable
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace HtmlUi.Cli;

/// <summary>Re-renders on every saved change (debounced), so a page can be watched in a PNG viewer without Unity.</summary>
internal static class WatchCommand
{
    /// <summary>Renders once, then again after each burst of file changes under the root, until Ctrl-C.</summary>
    public static async Task<int> RunAsync(CommandLine line)
    {
        string cwd = Directory.GetCurrentDirectory();
        Program.PageRelativePath(cwd, line.Page, line.Root, out string root);
        await RenderCommand.RunAsync(line).ConfigureAwait(false);
        using var stop = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
        using var watcher = new FileSystemWatcher(root) { IncludeSubdirectories = true, EnableRaisingEvents = true };
        var changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        FileSystemEventHandler poke = (_, _) => changed.TrySetResult();
        watcher.Changed += poke;
        watcher.Created += poke;
        watcher.Deleted += poke;
        watcher.Renamed += (_, _) => changed.TrySetResult();
        try
        {
            while (!stop.IsCancellationRequested)
            {
                await changed.Task.WaitAsync(stop.Token).ConfigureAwait(false);
                // Let a burst of saves settle before rendering the settled state.
                await Task.Delay(300, stop.Token).ConfigureAwait(false);
                changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                await RenderCommand.RunAsync(line).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) { }
        return 0;
    }
}
