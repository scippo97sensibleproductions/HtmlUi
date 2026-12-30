using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Paint.Display;

/// <summary>The background of the page fills the screen, however small html and body are.</summary>
[TestFixture]
internal sealed class CanvasBackgroundTests
{
    /// <summary>Opaque red and blue for canvas-propagation checks.</summary>
    private static readonly Color4 Red = new(1f, 0f, 0f, 1f), Blue = new(0f, 0f, 1f, 1f);

    /// <summary>Builds a 60x10 html>body pair with the given canvas/body colours.</summary>
    private static (LayoutBox Html, LayoutBox Body) Page(Color4 html, Color4 body, float bodyOpacity = 1f)
    {
        var document = HtmlParser.Parse("<!doctype html><html><body></body></html>", "t.html", new DiagnosticBag());
        var root = DisplayTestHelpers.Box(0, 0, 60, 10, s => s.BackgroundColor = html);
        var child = DisplayTestHelpers.Box(5, 0, 20, 10, s => (s.BackgroundColor, s.Opacity) = (body, bodyOpacity), root);
        root.Element = document.Root;
        child.Element = document.Body;
        return (root, child);
    }

    /// <summary>Renders at 60x40 and reads the bottom-right corner pixel.</summary>
    private static (int R, int G, int B) Corner(LayoutBox root)
    {
        var context = DisplayTestHelpers.Context();
        (context.ViewportWidth, context.ViewportHeight) = (60, 40);
        var pixel = DisplayTestHelpers.Px(DisplayTestHelpers.RenderBox(root, context, 60, 40, new DisplayTestHelpers.TestTextures(context)), 55, 35);
        return (pixel.R, pixel.G, pixel.B);
    }

    [Test] public void BodyFillsTheScreen() => Assert.AreEqual((255, 0, 0), Corner(Page(Color4.Transparent, Red).Html));

    [Test] public void HtmlWinsOverBody() => Assert.AreEqual((0, 0, 255), Corner(Page(Blue, Red).Html));

    [Test] public void OpacityOfBodyDoesNotTouchIt() => Assert.AreEqual((255, 0, 0), Corner(Page(Color4.Transparent, Red, 0f).Html));

    [Test] public void WithoutABackgroundTheGameShowsThrough() => Assert.AreEqual((255, 255, 255), Corner(Page(Color4.Transparent, Color4.Transparent).Html));
}
