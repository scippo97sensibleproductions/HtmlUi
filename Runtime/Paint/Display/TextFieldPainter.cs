#nullable enable
using HtmlUi.Css;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>Caret and selection of the text field that is being edited; both have the colour of the text.</summary>
internal static class TextFieldPainter
{
    private const float SelectionOpacity = 0.35f;

    /// <summary>The caret grows with the text, so that it stays visible in large fields.</summary>
    private const float CaretWidthPerFontSize = 1f / 14f;

    /// <summary>Goes below the text.</summary>
    public static void PaintSelection(QuadEmitter emit, in PaintStep step)
    {
        if (SelectionOf(step.Box) is not { } selection || selection.Start == selection.End) return;
        float left = TextFieldMetrics.XOf(step.Box, selection.Start), right = TextFieldMetrics.XOf(step.Box, selection.End);
        PaintBar(emit, step, left, right - left, SelectionOpacity);
    }

    /// <summary>Goes above the text.</summary>
    public static void PaintCaret(QuadEmitter emit, in PaintStep step)
    {
        if (SelectionOf(step.Box) is not { ShowsCaret: true } selection) return;
        PaintBar(emit, step, TextFieldMetrics.XOf(step.Box, selection.Caret), System.Math.Max(1f, step.Box.Style.FontSize * CaretWidthPerFontSize), 1f);
    }

    /// <summary>Selection of a visible element box, else null.</summary>
    private static TextSelection? SelectionOf(LayoutBox box)
        => box.Kind == BoxKind.Element && box.Style.Visibility == Visibility.Visible ? box.Element?.GetSelection() : null;

    /// <summary>Selection/caret bar over the text line.</summary>
    private static void PaintBar(QuadEmitter emit, in PaintStep step, float x, float width, float opacity)
    {
        var (top, height) = TextFieldMetrics.LineOf(step.Box);
        var color = BoxGeometry.WithOpacity(step.Box.Style.Color, step.Opacity * opacity);
        emit.Emit(new QuadShape { X = x, Y = top, W = width, H = height, Mode = PaintMode.Solid, Color = color, Texture = TextureRef.None, U1 = 1f, V1 = 1f }, step);
    }
}
