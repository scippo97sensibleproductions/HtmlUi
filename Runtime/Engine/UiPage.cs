#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Layout;
using HtmlUi.Paint;
using HtmlUi.Text;

namespace HtmlUi.Engine;

/// <summary>One loaded page: its document, what it looks like and how it reacts to input. Positions are in device px.</summary>
public sealed class UiPage
{
    /// <summary>Loads a page with its stylesheets and fonts through the loader. Without fonts, those of the computer are used.</summary>
    public static UiPage Load(string path, IResourceLoader loader, IImageMetrics images, ILocalFonts? fonts = null)
    {
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentNullException.ThrowIfNull(images);
        var loaded = new PageLoader(loader).Load(path);
        var diagnostics = loaded.Document.Diagnostics;
        ReferenceChecks.Report(loaded.Document, path);
        string ResolveUrl(string reference) => PageAddress.Resolve(loader, path, reference);

        var styles = new StyleEngine(diagnostics) { ResolveUrl = ResolveUrl };
        foreach (var sheet in loaded.Stylesheets) styles.AddStylesheet(sheet);
        var library = new FontLoader(loader, fonts ?? SystemFonts.Shared, diagnostics).Load(loaded.Stylesheets);
        return new UiPage(loaded.Document, new FramePipeline(loaded.Document, styles, library, new SafeImages(images), ResolveUrl));
    }

    /// <summary>Ends pages whose listeners change something every time.</summary>
    private const int MaxPasses = 3;

    private readonly FramePipeline frame;
    private readonly PageInput input;

    /// <summary>Virtual lists, whose rows depend on the scroll position.</summary>
    private readonly List<IPageRows> virtualLists = [];
    private readonly int ownerThread = Environment.CurrentManagedThreadId;
    private double? lastUpdate;
    private bool redrawPending;
    private bool inputPending;
    private bool isEndlessChangeReported;

    /// <summary>Creates a page from a loaded document and its pipeline (see <see cref="Load"/>).</summary>
    private UiPage(Document document, FramePipeline frame)
    {
        Document = document;
        this.frame = frame;
        input = new PageInput(document, () => frame.Order);
    }

    /// <summary>
    /// A page is main-thread state; calling it from another thread tears hover/focus/edit state into
    /// unnamed crashes. Refuse loudly instead: the fill code and loaders may work on other threads,
    /// but every Update and input call must happen on the thread that loaded the page.
    /// </summary>
    private void CheckThread()
    {
        if (Environment.CurrentManagedThreadId != ownerThread)
            throw new InvalidOperationException("A UiPage must be used from the thread that loaded it (the main thread); concurrent use corrupts focus, hover and editing state.");
    }

    /// <summary>The page document.</summary>
    public Document Document { get; }

    /// <summary>Diagnostics of this page (parse, load and runtime problems).</summary>
    public DiagnosticBag Diagnostics => Document.Diagnostics;

    /// <summary>Current display list (device px).</summary>
    public DisplayList DisplayList => frame.DisplayList;

    /// <summary>Glyph atlas used by the page.</summary>
    public GlyphAtlas Atlas => frame.Atlas;

    /// <summary>Baked texture cache.</summary>
    public BakedTextureCache Baked => frame.Baked;

    /// <summary>Root of the laid out boxes, null before the first update.</summary>
    public LayoutBox? RootBox => frame.RootBox;

    /// <summary>Device px per CSS px.</summary>
    public float Scale => frame.Scale;

    /// <summary>The element with the keyboard or gamepad focus, or null.</summary>
    public Element? FocusedElement => input.Focused;

    /// <summary>The open dialog that keeps all input to itself, or null.</summary>
    public Element? ModalRoot => input.Modal;

    /// <summary>The cursor property of what is under the pointer, such as "pointer"; null for the normal shape.</summary>
    public string? Cursor => input.Hovered is { } hovered ? ElementStyles.Find(hovered)?.Main?.Cursor : null;

    /// <summary>True for players who asked for less motion; @media (prefers-reduced-motion: reduce) follows it.</summary>
    public bool ReducedMotion { get => frame.ReducedMotion; set => frame.ReducedMotion = value; }

    /// <summary>Raised when the focus moves, with null when nothing has it any more.</summary>
    public event EventHandler<FocusChangedEventArgs> FocusChanged
    {
        add => input.FocusChanged += value;
        remove => input.FocusChanged -= value;
    }

    /// <summary>Raised when the pointer comes over another control that can be used, with null when it is over none.</summary>
    public event EventHandler<HoverChangedEventArgs> HoverChanged
    {
        add => input.HoverChanged += value;
        remove => input.HoverChanged -= value;
    }

    /// <summary>Raised when a control was clicked or submitted and no listener prevented it.</summary>
    public event EventHandler<ActivatedEventArgs> Activated
    {
        add => input.Activated += value;
        remove => input.Activated -= value;
    }

    /// <summary>Sets the device size; scale and layout viewport follow the meta viewport rule.</summary>
    public void SetViewport(int deviceWidth, int deviceHeight)
    {
        CheckThread();
        frame.SetViewport(deviceWidth, deviceHeight);
    }

    /// <summary>
    /// Computes styles and layout for the first time, so that code can measure and focus elements. Events such as the
    /// one of autofocus wait for the first Update, when listeners are connected.
    /// </summary>
    public void Prepare(double timeSeconds)
    {
        CheckThread();
        lastUpdate = timeSeconds;
        input.SetTime(timeSeconds);
        redrawPending = inputPending = true;
        frame.Update(timeSeconds);
    }

    /// <summary>Redoes whatever changed since the last call; returns true when a redraw is needed.</summary>
    public bool Update(double timeSeconds)
    {
        CheckThread();
        lastUpdate = timeSeconds;
        input.SetTime(timeSeconds);
        bool redraw = Refresh(timeSeconds) || redrawPending;
        redrawPending = false;
        return redraw;
    }

    /// <summary>Runs the pipeline once, then re-runs focus/hover follow-ups while listeners change the page.</summary>
    private bool Refresh(double timeSeconds)
    {
        bool documentChanged = Document.Dirty != DirtyKind.None || inputPending;
        inputPending = false;
        documentChanged |= FollowLists(isLaidOut: false);
        bool changed = UpdateFrame(timeSeconds);
        input.Field?.Update(timeSeconds);
        if (!changed && !documentChanged && Document.Dirty == DirtyKind.None) return false;
        if (documentChanged) input.Refresh();
        else input.RefreshHover();
        // Focus and hover that follow a change belong to the same frame, also when their listeners change the page again.
        for (int pass = 0; pass < MaxPasses && Document.Dirty != DirtyKind.None; pass++)
        {
            UpdateFrame(timeSeconds);
            input.Refresh();
        }
        if (Document.Dirty != DirtyKind.None)
        {
            UpdateFrame(timeSeconds);
            inputPending = true; // The next update brings focus and hover in line.
            ReportEndlessChange();
        }
        return true;
    }

    /// <summary>Styles, layout and paint. A layout can show other rows of a virtual list, which then need one as well.</summary>
    private bool UpdateFrame(double timeSeconds)
    {
        bool changed = frame.Update(timeSeconds);
        for (int pass = 0; pass < MaxPasses && changed && FollowLists(isLaidOut: true); pass++) frame.Update(timeSeconds);
        return changed;
    }

    /// <summary>Lets every virtual list build the rows it needs now; true when one did.</summary>
    private bool FollowLists(bool isLaidOut)
    {
        bool built = false;
        for (int i = 0; i < virtualLists.Count; i++) built |= virtualLists[i].Follow(isLaidOut); // Fill code may add a list.
        return built;
    }

    /// <summary>Keeps the rows of a virtual list in step with scrolling and focus from now on.</summary>
    internal void Follow(IPageRows list) => virtualLists.Add(list);

    /// <summary>Height of the layout viewport in CSS px.</summary>
    internal float ViewportHeight => frame.ViewportHeight;

    /// <summary>Lays out rows that were just built, without sending events. False before the first update.</summary>
    internal bool LayOutRows()
    {
        if (lastUpdate is not { } time) return false;
        if (Document.Dirty != DirtyKind.None) redrawPending |= inputPending |= UpdateFrame(time);
        return true;
    }

    /// <summary>Moves the focus without bringing the page up to date first, so that a removed element hands it over directly.</summary>
    internal bool HandFocusTo(Element element, bool visible) => input.Focus(element, visible);

    /// <summary>The keys can lead to rows that a virtual list has not built yet.</summary>
    private void PrepareStep()
    {
        bool built = false;
        for (int i = 0; i < virtualLists.Count; i++) built |= virtualLists[i].PrepareStep();
        if (built) LayOutRows();
    }

    /// <summary>HTML010 once when listeners keep changing the page every pass.</summary>
    private void ReportEndlessChange()
    {
        if (isEndlessChangeReported) return;
        isEndlessChangeReported = true;
        Diagnostics.Warn("HTML010", "a listener for focus or hover changes the page every time it runs, so the page never comes to rest",
            "change something only when it is different from before", "", 0, 0);
    }

    public void PointerMove(float x, float y)
    {
        CheckThread();
        input.PointerMove(ToCss(x), ToCss(y));
    }

    /// <summary>Without a size there is no scale yet.</summary>
    private float ToCss(float devicePx) => Scale > 0f ? devicePx / Scale : devicePx;

    /// <summary>True while a slider, a scrollbar, a selection or a dragged element follows the pointer. Keep sending its moves then, also from outside the page.</summary>
    public bool IsDragging => input.IsDragging;

    /// <summary>Presses a button at the pointer: 0 is the primary, 1 the secondary, 2 the middle one.</summary>
    public void PointerDown(int button)
    {
        CheckThread();
        input.PointerDown(button);
    }

    /// <summary>Releases a button; a control pressed and released by the primary button is clicked.</summary>
    public void PointerUp(int button)
    {
        CheckThread();
        input.PointerUp(button);
    }

    /// <summary>The pointer left the page: nothing is hovered or pressed any more.</summary>
    public void PointerLeave()
    {
        CheckThread();
        input.PointerLeave();
    }

    /// <summary>Scrolls what is under the pointer.</summary>
    public void Wheel(float dx, float dy)
    {
        CheckThread();
        input.Wheel(ToCss(dx), ToCss(dy));
    }

    /// <summary>Moves the focus; false when there is nothing in that direction.</summary>
    public bool Navigate(NavDirection direction)
    {
        CheckThread();
        PrepareStep();
        return input.Navigate(direction);
    }

    /// <summary>What the Tab key does: focuses the next control in the order of the page, or the previous one.</summary>
    public bool MoveFocus(bool backwards = false)
    {
        CheckThread();
        PrepareStep();
        return input.MoveFocus(backwards);
    }

    /// <summary>Clicks the focused control; false when nothing has the focus.</summary>
    public bool Submit()
    {
        CheckThread();
        return input.Submit();
    }

    /// <summary>The back key; false when the page has no use for it. During a drag it only ends the drag.</summary>
    public bool Cancel()
    {
        CheckThread();
        return input.Cancel();
    }

    /// <summary>The draggable that is on its way, by pointer or by keys, or null.</summary>
    public Element? DraggedElement => input.DraggedElement;

    /// <summary>
    /// The grab key: picks up the focused draggable, then the directions choose a place, and Submit or a second Grab drops.
    /// False when the focus is on nothing that can be dragged.
    /// </summary>
    public bool Grab()
    {
        CheckThread();
        return input.Grab();
    }

    /// <summary>Ends a drag without a drop, for example when the page is covered; false without one.</summary>
    public bool CancelDrag()
    {
        CheckThread();
        return input.CancelDrag();
    }

    /// <summary>The text field that is being edited, or null. While there is one, letters and arrow keys belong to it.</summary>
    public Element? EditedField => input.Field?.Element;

    /// <summary>Writes text into the edited field, from the keyboard or the clipboard.</summary>
    public void TypeText(string text)
    {
        CheckThread();
        input.Field?.Type(text);
    }

    /// <summary>Moves the caret or deletes in the edited field; select extends the selection, word goes word by word.</summary>
    public void PressEditKey(EditKey key, bool select = false, bool word = false)
    {
        CheckThread();
        input.Field?.Press(key, select, word);
    }

    /// <summary>The selected text of the edited field; empty without one and for passwords.</summary>
    public string SelectedText => input.Field?.SelectedText ?? "";

    /// <summary>Times style, layout and paint per frame; off by default and free then (see <see cref="FrameStats"/>).</summary>
    public bool FrameStatsEnabled
    {
        get => frame.StatsEnabled;
        set => frame.StatsEnabled = value;
    }

    /// <summary>What the last frame spent; all zero while stats are off.</summary>
    public FrameStats FrameStats => frame.LastStats;

    /// <summary>Cascade snapshots while set; a tool (the CLI inspect command) turns this on around an Update.</summary>
    public Css.CascadeTrace? CascadeTrace
    {
        get => frame.Trace;
        set => frame.Trace = value;
    }

    /// <summary>The font library behind this page, for tools that check glyph coverage.</summary>
    internal Text.FontLibrary Fonts => frame.Fonts;

    /// <summary>The topmost element at a point that may receive input, or null.</summary>
    public Element? HitTest(float x, float y) => input.HitTest(ToCss(x), ToCss(y))?.Element;

    /// <summary>
    /// Moves the focus; false when the element cannot have it. An element that was shown a moment ago can be focused at once.
    /// </summary>
    public bool Focus(Element element, bool visible = true)
    {
        CheckThread();
        if (lastUpdate is { } time && Document.Dirty != DirtyKind.None) redrawPending |= Refresh(time);
        return input.Focus(element, visible);
    }

    /// <summary>Scrolls every scrolling ancestor just enough to show the element; false when it is already visible or has no box.</summary>
    public bool ScrollIntoView(Element? element)
    {
        CheckThread();
        return element?.GetBox() is { } box && new ScrollController(Document).ScrollIntoView(box);
    }

    /// <summary>Scrolls the element's own box to a position, clamped to its range; false when it is already there or has no box or room.</summary>
    public bool ScrollTo(Element? element, float x, float y)
    {
        CheckThread();
        if (element?.GetBox() is not { } box) return false;
        var scroll = new ScrollController(Document);
        return scroll.ScrollTo(box, x, horizontal: true) | scroll.ScrollTo(box, y, horizontal: false);
    }

    /// <summary>Takes the focus away.</summary>
    public void Blur()
    {
        CheckThread();
        input.Blur();
    }
}
