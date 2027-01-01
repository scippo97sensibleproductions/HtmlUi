#nullable enable
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HtmlUi.Css;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>
/// Flattens a laid-out tree into its paint order. A stacking context paints itself, its layers below zero, its normal
/// boxes and then its other layers. A positioned box without z-index is a layer too, but the layers inside it compete
/// in the context around it.
/// </summary>
internal sealed class PaintTraversal
{
    /// <summary>Scratch normal-flow steps of the context being painted.</summary>
    private readonly List<PaintStep> normal = [];

    /// <summary>Scratch layers of the context being painted.</summary>
    private readonly List<LayeredBox> layers = [];

    /// <summary>Sequence being filled by the current build.</summary>
    private PaintSequence output = new();

    /// <summary>Builds the paint sequence for a laid-out root into the reused output.</summary>
    public void Build(LayoutBox root, PaintSequence sequence)
    {
        output = sequence;
        output.Clear();
        normal.Clear();
        layers.Clear();
        PaintAbove(root);
    }

    /// <summary>Paints a box and everything in it above what is there already, with no clip, transform or opacity around it.</summary>
    public void PaintAbove(LayoutBox box)
    {
        var outside = new EscapeState(-1, -1, 0f, 0f);
        PaintLayer(box, new PaintState(Affine2D.Identity, 1f, -1, -1, outside, outside, 0), isContext: true);
    }

    /// <summary>Paints one layer/context: own decoration, negative-z layers, content, normal flow, the rest.</summary>
    private void PaintLayer(LayoutBox box, in PaintState state, bool isContext)
    {
        if (!TryEnter(box, state, out var own, out var inner)) return;
        int group = StartGroup(box);
        int firstNormal = normal.Count, firstLayer = layers.Count;
        bool visible = box.Style.Visibility == Visibility.Visible;
        if (visible) output.Steps.Add(own);
        CollectNormal(box, inner);
        if (isContext) CollectLayers(box, inner);
        CollectionsMarshal.AsSpan(layers)[firstLayer..].Sort(LayeredBox.ByOrder);

        int next = firstLayer, end = layers.Count;
        for (; next < end && layers[next].ZIndex < 0; next++) PaintLayer(layers[next]);
        if (visible) AddContent(output.Steps, own, inner);
        for (int i = firstNormal; i < normal.Count; i++) output.Steps.Add(normal[i]);
        normal.RemoveRange(firstNormal, normal.Count - firstNormal);
        for (; next < end; next++) PaintLayer(layers[next]);
        layers.RemoveRange(firstLayer, end - firstLayer);
        if (visible && ScrollbarPainter.NeedsScrollbar(box)) output.Steps.Add(own with { Phase = PaintPhase.Scrollbar, Clip = inner.Clip });
        if (group >= 0) output.Groups[group] = output.Groups[group] with { EndStep = output.Steps.Count };
    }

    /// <summary>Adds an opacity group that starts with the next step; -1 for a box that does not fade.</summary>
    private int StartGroup(LayoutBox box)
    {
        float opacity = BoxTransforms.CleanOpacity(box.Style.Opacity);
        CssFilters? filter = box.Style.Filter;
        if (filter is { IsNone: true }) filter = null;
        if (opacity >= 1f && filter == null) return -1;
        output.Groups.Add(new OpacityGroup(output.Steps.Count, output.Steps.Count, opacity, filter));
        return output.Groups.Count - 1;
    }

    private void PaintLayer(in LayeredBox layer) => PaintLayer(layer.Box, layer.State, StackingLayer.IsContext(layer.Box));

    /// <summary>Steps of all descendants that are not in a layer, in tree order.</summary>
    private void CollectNormal(LayoutBox box, in PaintState state)
    {
        for (int i = 0; i < box.Children.Count; i++)
        {
            var child = box.Children[i];
            if (child.Kind == BoxKind.Text || StackingLayer.IsLayer(child) || !TryEnter(child, state, out var own, out var inner)) continue;
            bool visible = child.Style.Visibility == Visibility.Visible;
            if (visible)
            {
                normal.Add(own);
                AddContent(normal, own, inner);
            }
            CollectNormal(child, inner);
            if (visible && ScrollbarPainter.NeedsScrollbar(child)) normal.Add(own with { Phase = PaintPhase.Scrollbar, Clip = inner.Clip });
        }
    }

    /// <summary>Appends content (and text, when there is any) steps after decoration.</summary>
    private static void AddContent(List<PaintStep> steps, in PaintStep own, in PaintState inner)
    {
        steps.Add(own with { Phase = PaintPhase.Content });
        if (own.Box.Fragments.Count > 0 || own.Box.Element?.GetSelection() != null)
            steps.Add(own with { Phase = PaintPhase.Text, World = inner.World, Clip = inner.Clip, PolygonClip = inner.PolygonClip });
    }

    /// <summary>Layers that belong to the context being painted: everything down to the next contexts.</summary>
    private void CollectLayers(LayoutBox box, in PaintState state)
    {
        for (int i = 0; i < box.Children.Count; i++)
        {
            var child = box.Children[i];
            if (child.Kind == BoxKind.Text) continue;
            if (StackingLayer.IsLayer(child)) layers.Add(new LayeredBox(child, state, StackingLayer.ZIndexOf(child) ?? 0, layers.Count));
            if (!StackingLayer.IsContext(child) && TryEnter(child, state, out _, out var inner)) CollectLayers(child, inner);
        }
    }

    /// <summary>The box's own step and what its children start from; false when nothing in the box can be seen.</summary>
    private bool TryEnter(LayoutBox box, in PaintState state, out PaintStep own, out PaintState inner)
    {
        (own, inner) = (default, default);
        float opacity = state.Opacity * BoxTransforms.CleanOpacity(box.Style.Opacity);
        if (opacity <= 0f || state.Depth > BoxTransforms.MaxDepth) return false;
        var entry = box.Style.Position switch
        {
            Position.Absolute => state.Absolute,
            Position.Fixed => state.Fixed,
            _ => new EscapeState(state.Clip, state.PolygonClip, 0f, 0f),
        };
        var world = state.World
            .Multiply(Affine2D.Translate(BoxTransforms.Clean(box.X + entry.ScrollX), BoxTransforms.Clean(box.Y + entry.ScrollY)))
            .Multiply(BoxTransforms.ElementMatrix(box, box.Style));
        if (!world.IsFinite || world.Determinant == 0f) return false;
        // The box's own clips (overflow rect and/or clip-path polygon) chain onto the entry
        // heads: in flow those are the parent's accumulated heads; for a positioned box they
        // are its containing block's overflow head, but the polygon head accumulated between
        // it and the containing block - a clip-path clips the whole subtree, positioned
        // descendants included, without ever becoming a containing block.
        var (ownClip, ownPolygon) = output.ClipOf(box, new PaintStep(box, PaintPhase.Decoration, world, 1f, entry.Clip, entry.PolygonClip));
        // Overflow cuts what is inside the box, not its own border, background, shadow and outline; a clip-path cuts them too.
        own = new PaintStep(box, PaintPhase.Decoration, world, 1f, entry.Clip, ownPolygon);
        inner = Inside(box, own with { Clip = ownClip }, state, opacity);
        return true;
    }

    /// <summary>Children's starting state: own clips, own scroll applied, escapes reset at containing blocks.</summary>
    private static PaintState Inside(LayoutBox box, in PaintStep content, in PaintState state, float opacity)
    {
        int clip = content.Clip;
        int polygonClip = content.PolygonClip;
        float scrollX = BoxTransforms.Clean(box.ScrollX), scrollY = BoxTransforms.Clean(box.ScrollY);
        // At a containing block the rect escape restarts from this box's rect clip; anywhere
        // else it keeps the containing block's and undoes this box's scroll. The polygon escape
        // is always this box's accumulated polygon head: clip-paths between a positioned box
        // and its containing block clip it, and so do the containing block's own and beyond.
        var absoluteHere = new EscapeState(
            ContainingBlockRules.ForAbsolute(box) ? clip : state.Absolute.Clip,
            polygonClip,
            ContainingBlockRules.ForAbsolute(box) ? 0f : state.Absolute.ScrollX + scrollX,
            ContainingBlockRules.ForAbsolute(box) ? 0f : state.Absolute.ScrollY + scrollY);
        var fixedHere = new EscapeState(
            ContainingBlockRules.ForFixed(box) ? clip : state.Fixed.Clip,
            polygonClip,
            ContainingBlockRules.ForFixed(box) ? 0f : state.Fixed.ScrollX + scrollX,
            ContainingBlockRules.ForFixed(box) ? 0f : state.Fixed.ScrollY + scrollY);
        return new PaintState(content.World.Multiply(Affine2D.Translate(-scrollX, -scrollY)), opacity, clip, polygonClip,
            absoluteHere, fixedHere, state.Depth + 1);
    }
}
