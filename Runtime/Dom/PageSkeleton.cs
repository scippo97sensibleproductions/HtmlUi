#nullable enable
namespace HtmlUi.Dom;

/// <summary>The html/head/body skeleton a page parse starts from.</summary>
internal sealed class PageSkeleton
{
    private readonly Document document;
    private readonly HtmlTreeBuilder builder;

    /// <summary>Owns the html/head/body elements of one full-document parse.</summary>
    internal PageSkeleton(Document document, HtmlTreeBuilder builder)
    {
        this.document = document;
        this.builder = builder;
    }

    /// <summary>The html element, created by <see cref="Init"/>.</summary>
    internal Element? HtmlEl { get; private set; }

    /// <summary>The head element, created on first use.</summary>
    internal Element? HeadEl { get; private set; }

    /// <summary>The body element, created on first use.</summary>
    internal Element? BodyEl { get; private set; }

    /// <summary>True once any body content has been routed here; head-only tags stop going to head after this.</summary>
    internal bool BodyStarted { get; private set; }

    /// <summary>Creates html (as the document root), head and body, and opens html on the stack.</summary>
    internal void Init(OpenElements open)
    {
        HtmlEl = builder.CreateElement("html", 1, 1);
        HtmlEl.Parent = document;
        document.Root = HtmlEl;
        document.ChildList.Add(HtmlEl);
        open.Push(HtmlEl);
        EnsureHead(1);
        EnsureBody(1);
    }

    /// <summary>Creates (once) and returns the head element under html.</summary>
    internal Element EnsureHead(int line)
    {
        if (HeadEl != null) return HeadEl;
        HeadEl = builder.CreateElement("head", line, 1);
        HtmlTreeBuilder.AppendChildTo(HeadEl, HtmlEl!);
        document.Head = HeadEl;
        return HeadEl;
    }

    /// <summary>Creates (once) and returns the body element under html.</summary>
    internal Element EnsureBody(int line)
    {
        if (BodyEl != null) return BodyEl;
        BodyEl = builder.CreateElement("body", line, 1);
        HtmlTreeBuilder.AppendChildTo(BodyEl, HtmlEl!);
        document.Body = BodyEl;
        return BodyEl;
    }

    internal void MarkBodyStarted() => BodyStarted = true;

    /// <summary>True for the html/head/body elements themselves.</summary>
    internal bool IsSkeleton(Element el) => ReferenceEquals(el, HtmlEl) || ReferenceEquals(el, HeadEl) || ReferenceEquals(el, BodyEl);
}