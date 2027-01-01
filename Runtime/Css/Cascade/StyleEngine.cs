#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Keeps the computed styles of a document up to date and reports how much of the pipeline must rerun.</summary>
public sealed class StyleEngine
{
    private readonly DeclarationCompiler compiler;
    private readonly InlineStyles inlineStyles;
    private readonly StyleResolver resolver;
    private readonly List<Stylesheet> stylesheets = [];
    /// <summary>Scratch list of matched blocks for the element being restyled.</summary>
    private readonly List<MatchedBlock> blocks = [];

    /// <summary>Scratch cascade reused element to element.</summary>
    private readonly CascadedValues values = new();

    /// <summary>Resolves @keyframes into tracks.</summary>
    private readonly KeyframeResolver keyframes;

    /// <summary>Advances running animations each frame.</summary>
    private readonly StyleAnimator animator = new();

    /// <summary>Current rule index; rebuilt when sheets or the media environment change.</summary>
    private RuleIndex rules = new();

    /// <summary>Compiled rules by identity, so a viewport change re-indexes without recompiling.</summary>
    private readonly Dictionary<StyleRule, DeclarationBlock> compiled = new(ReferenceEqualityComparer.Instance);
    private bool areRulesOld = true;
    private bool areKeyframesOld = true;
    private MediaEnvironment environment;

    /// <summary>Creates an engine whose diagnostics go to <paramref name="diagnostics"/>.</summary>
    public StyleEngine(DiagnosticBag diagnostics)
    {
        compiler = new DeclarationCompiler(diagnostics);
        inlineStyles = new InlineStyles(compiler, diagnostics);
        resolver = new StyleResolver(diagnostics);
        keyframes = new KeyframeResolver(compiler, resolver, diagnostics);
    }

    /// <summary>True while styles change by time alone.</summary>
    public bool HasRunningAnimations => animator.IsRunning;

    /// <summary>When set, every restyle appends a cascade snapshot here (see <see cref="CascadeTrace"/>).</summary>
    public CascadeTrace? Trace { get; set; }

    /// <summary>Boxes recomputed by the last Update that restyled.</summary>
    public int LastRestyled { get; private set; }

    /// <summary>Boxes the last Update kept from cache.</summary>
    public int LastSkipped { get; private set; }

    /// <summary>Turns addresses in style attributes, which are relative to the page, into ones that are valid everywhere.</summary>
    public Func<string, string>? ResolveUrl
    {
        get => inlineStyles.ResolveUrl;
        set => inlineStyles.ResolveUrl = value;
    }

    /// <summary>What @media and the viewport units depend on.</summary>
    public MediaEnvironment Environment
    {
        get => environment;
        set
        {
            areRulesOld |= value != environment;
            environment = value;
        }
    }

    /// <summary>Sets the viewport size used by @media and viewport units.</summary>
    public void SetViewport(float width, float height) => Environment = environment with { Width = width, Height = height };

    /// <summary>Drops the stylesheets of the page; the default styles of HTML stay.</summary>
    public void ClearStylesheets()
    {
        stylesheets.Clear();
        compiled.Clear();
        resolver.ClearReports();
        areRulesOld = areKeyframesOld = true;
    }

    /// <summary>Adds a stylesheet; it wins over the ones added before it.</summary>
    public void AddStylesheet(Stylesheet stylesheet)
    {
        stylesheets.Add(stylesheet);
        areRulesOld = areKeyframesOld = true;
    }

    /// <summary>Recomputes styles where needed and returns what the caller must redo.</summary>
    public DirtyKind Update(Document document, double timeSeconds)
    {
        ArgumentNullException.ThrowIfNull(document);
        var dirty = document.Dirty | animator.Tick(timeSeconds);
        if (!areRulesOld && (dirty & (DirtyKind.Style | DirtyKind.Structure)) == 0) return dirty;
        if (areRulesOld) rules = IndexRules();
        areRulesOld = false;
        resolver.ViewportWidth = environment.Width;
        resolver.ViewportHeight = environment.Height;

        var changes = dirty & ~DirtyKind.Style;
        LastRestyled = LastSkipped = 0;
        var siblings = new SiblingIndex();
        animator.Clear();
        foreach (var element in document.Elements) changes |= Restyle(element, siblings, timeSeconds);
        return changes;
    }

    /// <summary>Rebuilds the rule index from the user-agent sheet plus the page sheets, in order.</summary>
    private RuleIndex IndexRules()
    {
        var index = new RuleIndex();
        index.Add(UserAgentStylesheet.Sheet, true, environment, Compile);
        foreach (var sheet in stylesheets) index.Add(sheet, false, environment, Compile);
        if (areKeyframesOld) CompileKeyframes();
        return index;
    }

    /// <summary>A new window size only chooses among the rules, so each of them is compiled once.</summary>
    private DeclarationBlock Compile(StyleRule rule)
    {
        if (!compiled.TryGetValue(rule, out var block)) compiled.Add(rule, block = compiler.Compile(rule.Declarations));
        return block;
    }

    /// <summary>Recompiles all @keyframes of the current sheets; later sheets replace same-named rules.</summary>
    private void CompileKeyframes()
    {
        areKeyframesOld = false;
        keyframes.Clear();
        foreach (var sheet in stylesheets)
            foreach (var rule in sheet.Keyframes.Values) keyframes.Add(rule);
    }

    /// <summary>Parents come first in document order, so the parent's style is already new.</summary>
    private DirtyKind Restyle(Element element, SiblingIndex siblings, double time)
    {
        var styles = ElementStyles.Of(element);
        var parent = StylePlace.Of(element).ParentElement is { } parentElement ? ElementStyles.Of(parentElement) : null;

        // The options of a select are inside its list, not inside the closed control.
        bool isInPicker = element.ParentElement is { } around && FormControls.IsSelect(around);
        var parentSlot = isInPicker ? parent!.PickerSlot : parent?.MainSlot;
        var context = ContextBelow(parentSlot, isInPicker ? parent!.IsPickerRendered : parent is not { IsRendered: false }, inlineStyles.Of(element), FractionOf(element), element.GetAttribute("dir") ?? "");
        var changes = Restyle(element, PseudoElement.None, styles.MainSlot, context, siblings, time);
        var main = styles.Main = styles.MainSlot.Style.Current!;
        styles.IsRendered = context.IsParentRendered && main.Display != Display.None;
        if (parent == null) resolver.RootFontSize = main.FontSize;

        var pseudoContext = ContextBelow(styles.MainSlot, styles.IsRendered, null, null);
        changes |= Restyle(element, PseudoElement.Before, styles.BeforeSlot, pseudoContext, siblings, time);
        changes |= Restyle(element, PseudoElement.After, styles.AfterSlot, pseudoContext, siblings, time);
        styles.Before = styles.BeforeSlot.Current;
        styles.After = styles.AfterSlot.Current;
        changes |= Restyle(element, PseudoElement.Placeholder, styles.PlaceholderSlot, pseudoContext, siblings, time);
        changes |= Restyle(element, PseudoElement.Selection, styles.SelectionSlot, pseudoContext, siblings, time);
        styles.Placeholder = styles.PlaceholderSlot.Current;
        styles.Selection = styles.SelectionSlot.Current;
        if (FormControls.IsSelect(element)) changes |= RestylePicker(element, styles, siblings, time);
        if (ChangesContent(changes)) element.MarkContentChanged();
        return changes;
    }

    /// <summary>The two boxes only a select has: its list, which exists while it is open, and its arrow.</summary>
    private DirtyKind RestylePicker(Element select, ElementStyles styles, SiblingIndex siblings, double time)
    {
        bool wasRendered = styles.IsPickerRendered;
        bool isOpen = styles.IsRendered && (select.State & ElementState.Open) != 0;
        var changes = Restyle(select, PseudoElement.Picker, styles.PickerSlot, ContextBelow(styles.MainSlot, isOpen, null, null), siblings, time);
        changes |= Restyle(select, PseudoElement.PickerIcon, styles.PickerIconSlot, ContextBelow(styles.MainSlot, styles.IsRendered, null, null), siblings, time);
        styles.Picker = styles.PickerSlot.Current;
        styles.PickerIcon = styles.PickerIconSlot.Current;
        styles.IsPickerRendered = isOpen && styles.Picker is { Display: not Display.None };
        return styles.IsPickerRendered == wasRendered ? changes : changes | DirtyKind.Structure;
    }

    /// <summary>Before/after exist only when a rule gives them content; placeholder and selection are styles, not boxes.</summary>
    private static bool NeedsContent(PseudoElement pseudo) => pseudo is PseudoElement.Before or PseudoElement.After;

    /// <summary>True for changes after which the element and what is around it need a new layout.</summary>
    internal static bool ChangesContent(DirtyKind changes) => (changes & (DirtyKind.Layout | DirtyKind.Structure)) != 0;

    /// <summary>Sliders and progress bars give their position to CSS as --value, from 0 to 1.</summary>
    private static double? FractionOf(Element element)
        => FormControls.IsRange(element) || element.TagName is "progress" or "meter" ? RangeValue.Of(element).Fraction : null;

    /// <summary>The context a child (or pseudo-element) is styled under: parent slot, its version, and rendered state.</summary>
    private StyleContext ContextBelow(StyleSlot? parent, bool isParentRendered, DeclarationBlock? styleText, double? fraction, string dirAttribute = "")
        => new(rules, styleText, fraction, parent, parent?.Style.InheritedVersion ?? 0, isParentRendered, resolver.RootFontSize, dirAttribute);

    /// <summary>Restyles one box (main or pseudo) when its <see cref="StyleSlot"/> says the inputs changed.</summary>
    private DirtyKind Restyle(Element element, PseudoElement pseudo, StyleSlot slot, in StyleContext context, SiblingIndex siblings, double time)
    {
        rules.Collect(element, pseudo, siblings, blocks);
        // Most elements have no ::before or ::after, now or before.
        if (NeedsContent(pseudo) && blocks.Count == 0 && slot.Current == null) return DirtyKind.None;
        var changes = DirtyKind.None;
        if (slot.TakeOver(blocks, context))
        {
            LastRestyled++;
            var parent = context.Parent?.Style.Current;
            var style = Compute(pseudo, context, parent);
            if (Trace != null) Trace.Add(Snapshot(element, pseudo));
            bool isRendered = context.IsParentRendered && style is { Display: not Display.None };
            // Hardly any element has ::before or ::after, so nothing is kept for those that never did.
            if (style == null && slot.Current == null) return changes;
            changes = slot.Style.Restyle(style, isRendered, time, spec => keyframes.Resolve(spec, values, style!, parent));
            slot.Style.DispatchEndEvents(element);
        }
        else LastSkipped++;
        if (slot.Current != null) animator.Track(element, pseudo, slot.Style);
        return changes;
    }

    /// <summary>A text snapshot of the current cascade scratch, for the trace.</summary>
    private CascadeTraceEntry Snapshot(Element element, PseudoElement pseudo)
    {
        var matched = new List<string>(blocks.Count);
        foreach (var block in blocks)
            matched.Add($"specificity={block.Specificity} order={block.Order} ua={block.IsUserAgent} declarations={block.Block.Properties.Length}");
        var winners = new List<string>();
        var seenWinners = new HashSet<string>(StringComparer.Ordinal);
        foreach (var winner in values.Winners)
        {
            if (winner == null) continue;
            string line = $"{winner.Property.Name}: {winner.Value}{(winner.Important ? " !important" : "")} ({winner.Source.Source}:{winner.Source.Line})";
            if (seenWinners.Add(line)) winners.Add(line);
        }
        var variables = new List<string>(values.Variables.Count);
        foreach (var pair in values.Variables) variables.Add($"{pair.Key}: {pair.Value}");
        return new CascadeTraceEntry
        {
            Element = element,
            Pseudo = pseudo switch
            {
                PseudoElement.Before => "before",
                PseudoElement.After => "after",
                PseudoElement.Picker => "picker",
                PseudoElement.PickerIcon => "picker-icon",
                _ => "",
            },
            Matched = matched,
            Winners = winners,
            Variables = variables,
        };
    }

    /// <summary>The style from the collected blocks. A pseudo-element exists only when one of them gives it content.</summary>
    private ComputedStyle? Compute(PseudoElement pseudo, in StyleContext context, ComputedStyle? parent)
    {
        if (NeedsContent(pseudo) && blocks.Count == 0) return null;
        values.Fill(blocks, context.StyleText);
        if (context.Fraction is { } fraction) values.Variables["--value"] = fraction.ToString("0.######", CultureInfo.InvariantCulture);
        var style = resolver.Resolve(values.Winners, values.Variables, parent, dir: context.DirAttribute);
        return !NeedsContent(pseudo) || style.Content != null ? style : null;
    }
}
