#nullable enable
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using HtmlUi.Css;
using HtmlUi.Engine;
using HtmlUi.Raster;

namespace HtmlUi.Cli;

/// <summary>Renders one page to a PNG so a page can be eyeballed or diffed outside the editor.</summary>
internal static class RenderCommand
{
    /// <summary>Loads the page, advances it by the requested time and writes the PNG.</summary>
    public static async Task<int> RunAsync(CommandLine line)
    {
        string cwd = Directory.GetCurrentDirectory();
        string pagePath = Program.PageRelativePath(cwd, line.Page, line.Root, out string root);
        var loader = new FolderLoader(root);
        var images = new FolderImages(loader);
        UiPage page = UiPage.Load(pagePath, loader, images);
        if (line.Language.Length > 0) PageTexts.Translate(page.Document, TranslationTable.Parse(await File.ReadAllTextAsync(Path.GetFullPath(line.Language, cwd)).ConfigureAwait(false)));
        if (!line.States.Apply(page.Document, out string stateError))
        {
            await Console.Error.WriteLineAsync(stateError).ConfigureAwait(false);
            return 1;
        }
        page.SetViewport(line.Width, line.Height);
        double time = 0;
        page.Update(time);
        line.Input.Play(page, ref time);
        page.Update(time + line.Time);

        var target = new RasterImage(line.Width, line.Height);
        var textures = new PageTextures(page.Atlas, page.Baked, images);
        var stopwatch = Stopwatch.StartNew();
        await Task.Run(() => SoftwareRasterizer.Render(page.DisplayList, textures, target, Color4.Black)).ConfigureAwait(false);
        stopwatch.Stop();
        if (line.Overlay.Length > 0) DebugOverlay.Draw(target, page, line.Overlay);
        await Task.Run(() => PngWriter.Save(target, line.OutputPath)).ConfigureAwait(false);
        foreach (var diagnostic in page.Diagnostics.Items) await Console.Error.WriteLineAsync(diagnostic.ToString()).ConfigureAwait(false);
        await Console.Out.WriteLineAsync($"{line.OutputPath} {line.Width}x{line.Height}, {stopwatch.ElapsedMilliseconds} ms").ConfigureAwait(false);
        return 0;
    }
}