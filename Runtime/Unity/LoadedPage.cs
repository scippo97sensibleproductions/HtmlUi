#nullable enable
using System;
using HtmlUi.Engine;

namespace HtmlUi.Unity;

/// <summary>Everything that lives exactly as long as one UiPage.</summary>
internal sealed class LoadedPage : IDisposable
{
    private readonly HtmlUiServices services;
    private bool disposed;

    /// <summary>Holds the bundle parts; created only by <see cref="Load"/>.</summary>
    private LoadedPage(UiPage page, HtmlUiServices services, HtmlUiTextures textures, HtmlUiInput input, HtmlUiConsoleReporter reporter)
    {
        this.services = services;
        Page = page;
        Textures = textures;
        Input = input;
        Reporter = reporter;
    }

    /// <summary>Loads a page bundle; created textures are released when loading throws.</summary>
    public static LoadedPage Load(string path, HtmlUiServices services, RuntimeTextures runtime, TranslationTable? translation, IHtmlUiInputSource inputSource, int width, int height, double nowSeconds)
    {
        var reporter = new HtmlUiConsoleReporter();
        var textures = new HtmlUiTextures(services.Loader, reporter.Report, runtime);
        try
        {
            UiPage page = UiPage.Load(path, services.Loader, textures, services.Fonts);
            if (translation != null) PageTexts.Translate(page.Document, translation);
            page.SetViewport(width, height);
            var input = new HtmlUiInput(inputSource, page, services);
            input.SkipNextFrame();
            var bundle = new LoadedPage(page, services, textures, input, reporter);
            reporter.Poll(page.Diagnostics);
            page.Prepare(nowSeconds);
            return bundle;
        }
        catch
        {
            textures.Dispose();
            throw;
        }
    }

    /// <summary>The loaded page.</summary>
    public UiPage Page { get; }

    /// <summary>Textures decoded for this page.</summary>
    public HtmlUiTextures Textures { get; }

    /// <summary>Input driver bound to this page.</summary>
    public HtmlUiInput Input { get; private set; }

    /// <summary>Diagnostic reporter for this page.</summary>
    public HtmlUiConsoleReporter Reporter { get; }

    /// <summary>Replaces the input driver, clearing hover on the old one first.</summary>
    public void BindInput(IHtmlUiInputSource source)
    {
        Input.ClearHover();
        Input.Dispose();
        Input = new HtmlUiInput(source, Page, services);
        Input.SkipNextFrame();
    }

    /// <summary>Releases textures owned by this page.</summary>
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        Input.Dispose();
        Textures.Dispose();
    }
}
