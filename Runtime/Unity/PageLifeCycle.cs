#nullable enable
namespace HtmlUi.Unity;

/// <summary>Remembers load and draw requests until the host asks for a decision.</summary>
internal sealed class PageLifeCycle
{
    private bool loadRequested;
    private bool drawRequested;

    /// <summary>Requests a page load on the next decision.</summary>
    public void RequestLoad() => loadRequested = true;

    /// <summary>Requests a page draw on the next decision that has a page.</summary>
    public void RequestDraw() => drawRequested = true;

    /// <summary>True while a load waits for the next frame.</summary>
    public bool IsLoadRequested => loadRequested;

    /// <summary>True once for each request to load.</summary>
    public bool TakeLoad()
    {
        bool taken = loadRequested;
        loadRequested = false;
        return taken;
    }

    /// <summary>True when the page has to be drawn now. Without a page the request stays.</summary>
    public bool TakeDraw(bool hasPage, bool pageDirty)
    {
        if (!hasPage || !pageDirty && !drawRequested) return false;
        drawRequested = false;
        return true;
    }
}
