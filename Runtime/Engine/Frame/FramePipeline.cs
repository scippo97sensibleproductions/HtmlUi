#nullable enable
using System;
using System.Diagnostics;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Layout;
using HtmlUi.Paint;
using HtmlUi.Text;

namespace HtmlUi.Engine;

/// <summary>Turns a document into a display list and redoes only the steps that changes require.</summary>
internal sealed class FramePipeline
{
    /// <summary>The page document.</summary>
    private readonly Document document;

    /// <summary>Style computation and animation clock.</summary>
    private readonly StyleEngine styles;

    /// <summary>Box-tree layout.</summary>
    private readonly LayoutEngine layout = new();

    /// <summary>Layout inputs (fonts, images, viewport).</summary>
    private readonly LayoutContext layoutContext;

    /// <summary>Display-list builder.</summary>
    private readonly DisplayListBuilder painter = new();

    /// <summary>Paint inputs (atlas, baked cache, scale).</summary>
    private readonly PaintContext paintContext;

    /// <summary>Design-size scale rule of the page.</summary>
    private readonly ViewportScale viewport;

    /// <summary>Shared paint order, rebuilt when needed.</summary>
    private readonly PaintOrder order = new();
    private bool isOrderOld;
    private bool areMissingGlyphsReported;
    private bool isDamageReported;

    /// <summary>Wires document, styles, fonts, images and URL resolution into one pipeline.</summary>
    public FramePipeline(Document document, StyleEngine styles, FontLibrary fonts, IImageMetrics images, Func<string, string> resolveUrl)
    {
        this.document = document;
        this.styles = styles;
        layoutContext = new LayoutContext { Fonts = fonts, Images = images, ResolveUrl = resolveUrl };
        paintContext = new PaintContext { Atlas = Atlas, Baked = Baked, Images = images };
        viewport = ViewportScale.Of(document);
    }

    /// <summary>Current display list (device px).</summary>
    public DisplayList DisplayList { get; } = new();

    /// <summary>Glyph atlas of the page.</summary>
    public GlyphAtlas Atlas { get; } = new();

    /// <summary>Baked gradient/mask cache.</summary>
    public BakedTextureCache Baked { get; } = new();

    /// <summary>Device px per CSS px.</summary>
    public float Scale => paintContext.Scale;

    /// <summary>Height of the layout viewport in CSS px.</summary>
    public float ViewportHeight => layoutContext.ViewportHeight;

    public bool ReducedMotion
    {
        get => styles.Environment.ReducedMotion;
        set
        {
            if (value == ReducedMotion) return;
            styles.Environment = styles.Environment with { ReducedMotion = value };
            document.Invalidate(DirtyKind.Style);
        }
    }

    /// <summary>Root of the laid out boxes, null before the first update.</summary>
    public LayoutBox? RootBox { get; private set; }

    /// <summary>Where the boxes are now, null before the first update. A page that scrolled since the last frame is looked at again.</summary>
    public PaintOrder? Order
    {
        get
        {
            if (RootBox == null) return null;
            if (isOrderOld || document.Dirty != DirtyKind.None) order.Build(RootBox);
            isOrderOld = document.Dirty != DirtyKind.None;
            return order;
        }
    }

    /// <summary>Sizes of 0, as from a minimised window, are ignored.</summary>
    public void SetViewport(int deviceWidth, int deviceHeight)
    {
        if (deviceWidth <= 0 || deviceHeight <= 0) return;
        float scale = viewport.For(deviceWidth, deviceHeight);
        float width = deviceWidth / scale, height = deviceHeight / scale;
        if (scale == paintContext.Scale && width == layoutContext.ViewportWidth && height == layoutContext.ViewportHeight) return;
        paintContext.Scale = scale;
        layoutContext.ViewportWidth = paintContext.ViewportWidth = width;
        layoutContext.ViewportHeight = paintContext.ViewportHeight = height;
        styles.SetViewport(width, height);
        document.Invalidate(DirtyKind.Layout);
    }

    /// <summary>TEXT001 once when the atlas ran out of room.</summary>
    private void ReportMissingGlyphs()
    {
        if (!Atlas.IsTooSmall || areMissingGlyphsReported) return;
        areMissingGlyphsReported = true;
        document.Diagnostics.Warn("TEXT001", "some letters are missing: the page shows too many different letters and font sizes at once",
            "use fewer font sizes, or smaller ones", "", 0, 0);
    }

    /// <summary>TEXT002 once when a used font turns out damaged.</summary>
    private void ReportDamagedFont()
    {
        if (isDamageReported || layoutContext.Fonts?.DamagedFace is not { } face) return;
        isDamageReported = true;
        document.Diagnostics.Warn("TEXT002", $"the font '{face.Name}' is damaged: some letters or their spacing are missing", "replace the font file", "", 0, 0);
    }

    /// <summary>Font library of the page, for tools that check glyph coverage.</summary>
    internal FontLibrary Fonts => layoutContext.Fonts!;

    /// <summary>When true, each Update times its stages into <see cref="LastStats"/>; off costs nothing.</summary>
    public bool StatsEnabled { get; set; }

    /// <summary>Stage times and sizes of the last Update; zero while stats are off.</summary>
    public FrameStats LastStats { get; private set; }

    /// <summary>Cascade tracing switches straight through to the style engine.</summary>
    public CascadeTrace? Trace
    {
        get => styles.Trace;
        set => styles.Trace = value;
    }

    /// <summary>Returns true when the display list is new.</summary>
    public bool Update(double timeSeconds)
    {
        var watch = StatsEnabled ? Stopwatch.StartNew() : null;
        var changes = styles.Update(document, timeSeconds);
        long afterStyle = watch?.ElapsedMilliseconds ?? 0;
        document.ClearDirty();
        if (changes == DirtyKind.None) return false;
        if (changes != DirtyKind.Paint || RootBox == null) RootBox = layout.Layout(document, layoutContext);
        long afterLayout = watch?.ElapsedMilliseconds ?? 0;
        order.Build(RootBox);
        isOrderOld = false;
        painter.Build(order, paintContext, DisplayList);
        if (StatsEnabled)
        {
            long total = watch!.ElapsedMilliseconds;
            LastStats = new FrameStats(
                afterStyle, afterLayout - afterStyle, total - afterLayout,
                styles.LastRestyled, styles.LastSkipped,
                DisplayList.VertexCount, DisplayList.IndexCount, DisplayList.Batches.Count, DisplayList.LayerCount);
        }
        Baked.Trim();
        ReportMissingGlyphs();
        ReportDamagedFont();
        return true;
    }
}
