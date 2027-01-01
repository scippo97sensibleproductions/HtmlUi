#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>
/// Fills a DisplayList from a laid-out tree by walking the shared paint sequence. When the glyph atlas
/// starts over mid-build, the list is built again, and glyphs that then find no room are left out; boxes with a null style paint as default-styled.
/// </summary>
public sealed class DisplayListBuilder
{
    /// <summary>Shared quad emitter; stateless between builds.</summary>
    private readonly QuadEmitter emit = new();

    /// <summary>End steps of the opacity groups that are being painted, innermost last.</summary>
    private readonly Stack<int> groupEnds = new();

    /// <summary>Builds the display list for laid-out boxes into the reused output list.</summary>
    public void Build(PaintOrder order, PaintContext context, DisplayList output)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);
        if (order.Root is not { } root) return;
        int gen = context.Atlas?.Generation ?? 0;
        EmitSequence(root, order.Sequence, context, output);
        if (context.Atlas is null || context.Atlas.Generation == gen) return;
        // The atlas now holds only glyphs of this frame. Starting over again would exchange glyphs that are already in the list.
        context.Atlas.KeepsWhenFull = true;
        try { EmitSequence(root, order.Sequence, context, output); }
        finally { context.Atlas.KeepsWhenFull = false; }
    }

    /// <summary>One full pass: canvas background, then every step in paint order.</summary>
    private void EmitSequence(LayoutBox root, PaintSequence sequence, PaintContext context, DisplayList output)
    {
        output.Clear();
        float scale = SanitizedScale(context);
        emit.Begin(output, scale, sequence);
        emit.Groups.Begin(output, System.MathF.Floor(context.ViewportWidth * scale + 0.01f), System.MathF.Floor(context.ViewportHeight * scale + 0.01f));
        groupEnds.Clear();
        int nextGroup = 0;
        var canvas = context.ViewportWidth > 0f && context.ViewportHeight > 0f ? CanvasBackground.SourceOf(root) : null;
        if (canvas is not null) CanvasBackground.Paint(emit, canvas, context);
        var steps = sequence.Steps;
        for (int i = 0; i < steps.Count; i++)
        {
            EndGroups(i);
            for (; nextGroup < sequence.Groups.Count && sequence.Groups[nextGroup].FirstStep == i; nextGroup++)
            {
                if (sequence.Groups[nextGroup].EndStep == i) continue;
                emit.Groups.Start(sequence.Groups[nextGroup].Opacity, sequence.Groups[nextGroup].Filter);
                groupEnds.Push(sequence.Groups[nextGroup].EndStep);
            }
            var step = steps[i];
            switch (step.Phase)
            {
                case PaintPhase.Decoration:
                    PaintDecoration(step, context, step.Box == canvas);
                    break;
                case PaintPhase.Content:
                    PaintContent(step, sequence, context);
                    break;
                case PaintPhase.Text:
                    TextFieldPainter.PaintSelection(emit, step);
                    TextPainter.Paint(emit, step, context);
                    TextFieldPainter.PaintCaret(emit, step);
                    break;
                case PaintPhase.Scrollbar:
                    ScrollbarPainter.Paint(emit, step);
                    break;
            }
        }
        EndGroups(steps.Count);
    }

    /// <summary>Applies the opacity of all groups that end before a step.</summary>
    private void EndGroups(int step)
    {
        while (groupEnds.Count > 0 && groupEnds.Peek() <= step)
        {
            groupEnds.Pop();
            emit.Groups.End();
        }
    }

    /// <summary>Decoration phase: outer shadow, background, inset shadow, border.</summary>
    private void PaintDecoration(in PaintStep step, PaintContext context, bool backgroundPainted)
    {
        ShadowPainter.PaintOuter(emit, step);
        if (!backgroundPainted) BackgroundPainter.Paint(emit, step, context);
        ShadowPainter.PaintInset(emit, step);
        BorderPainter.Paint(emit, step, context);
    }

    /// <summary>Content phase: the replaced image of the box, when it has one. The box's own overflow cuts it, but not the hit test that uses the same step.</summary>
    private void PaintContent(in PaintStep step, PaintSequence sequence, PaintContext context)
    {
        var box = step.Box;
        if (SvgPainter.TryPaint(emit, step)) return;
        if (string.IsNullOrEmpty(box.ImageSource)) return;
        float nw = 0f, nh = 0f;
        context.Images?.TryGetSize(box.ImageSource, out nw, out nh);
        ImagePainter.Paint(emit, step with { Clip = sequence.ClipOf(box, step).Rect }, box.ImageSource, nw, nh);
    }

    /// <summary>Paint scale, or 1 when missing/non-finite.</summary>
    private static float SanitizedScale(PaintContext context)
    {
        float s = context.Scale;
        return float.IsFinite(s) && s > 0f ? s : 1f;
    }
}
