using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Tests.Css.Animation;

/// <summary>A styled document whose clock the test moves.</summary>
internal sealed class AnimatedPage
{
    private readonly StyleEngine engine;
    private readonly Document document;

    /// <summary>Parses body+css and styles once at time 0.</summary>
    public AnimatedPage(string css, string body)
    {
        document = HtmlParser.Parse($"<!doctype html><html><head><title>t</title></head><body>{body}</body></html>", "t.html", Diagnostics);
        engine = new StyleEngine(Diagnostics);
        engine.SetViewport(1000f, 500f);
        engine.AddStylesheet(CssParser.Parse(css, "t.css", 1, Diagnostics));
        At(0);
    }

    /// <summary>Diagnostics of parsing and styling.</summary>
    public DiagnosticBag Diagnostics { get; } = new();

    /// <summary>True while any animation/transition runs.</summary>
    public bool IsRunning => engine.HasRunningAnimations;

    /// <summary>Advances the style clock to a time and returns the dirty flags.</summary>
    public DirtyFlags At(double time)
    {
        var changes = engine.Update(document, time);
        document.ClearDirty();
        return changes;
    }

    /// <summary>Element by id.</summary>
    public Element this[string id] => document.GetElementById(id);
    public ComputedStyle Style(string id = "x") => ElementStyles.Of(this[id]).Main;
    public ComputedStyle Before(string id = "x") => ElementStyles.Of(this[id]).Before;
}
