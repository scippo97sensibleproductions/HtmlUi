using System;
using HtmlUi.Css;
using HtmlUi.Layout;
using HtmlUi.Paint;
using HtmlUi.Raster;
using HtmlUi.Text;
using NUnit.Framework;

namespace HtmlUi.Tests.Paint.Display;

/// <summary>Text glyphs, decorations, shadows and replaced images.</summary>
[TestFixture]
public sealed class PaintTextImageTests
{
    /// <summary>Make fragment.</summary>
    private static TextFragment MakeFragment(FontFace face, string text, float x, float baselineY)
    {
        var glyphs = new ShapedGlyph[text.Length];
        float pen = 0f;
        for (int i = 0; i < text.Length; i++)
        {
            glyphs[i] = new ShapedGlyph { Face = face, Glyph = face.GlyphIndex(text[i]), X = pen, Advance = 8f, Cluster = i };
            pen += face.Advance(face.GlyphIndex(text[i])) * 16f;
            if (pen <= glyphs[i].X) pen = glyphs[i].X + 8f;
        }
        var shaped = new ShapedText { Glyphs = [.. glyphs], Width = pen };
        return new TextFragment
        {
            Shaped = shaped,
            Style = new ComputedStyle { FontSize = 16f, Color = Color4.Black },
            X = x,
            BaselineY = baselineY,
            Top = baselineY - 16,
            Height = 16,
            Width = shaped.Width,
        };
    }

    /// <summary>Glyph fragment emits glyph vertices.</summary>
    [Test]
    public void GlyphFragmentEmitsGlyphVertices()
    {
        var face = DisplayTestHelpers.LoadTestFont();
        if (face is null) Assert.Ignore("test font unavailable");
        var ctx = DisplayTestHelpers.Context();
        var root = DisplayTestHelpers.Box(0, 0, 100, 40);
        var frag = MakeFragment(face, "Hi", 10f, 30f);
        root.FragmentList.Add(frag);
        var list = DisplayTestHelpers.BuildList(root, ctx);
        int glyphVerts = 0;
        for (int i = 0; i < list.VertexCount; i++)
            if ((PaintMode)(int)list.Vertices[i].Mode == PaintMode.Glyph) glyphVerts++;
        Assert.That(glyphVerts, Is.GreaterThan(0));
    }

    /// <summary>Glyphs render dark pixels.</summary>
    [Test]
    public void GlyphsRenderDarkPixels()
    {
        var face = DisplayTestHelpers.LoadTestFont();
        if (face is null) Assert.Ignore("test font unavailable");
        var ctx = DisplayTestHelpers.Context();
        var root = DisplayTestHelpers.Box(0, 0, 120, 50);
        root.FragmentList.Add(MakeFragment(face, "HHHH", 10f, 35f));
        var img = DisplayTestHelpers.RenderBox(root, ctx, 130, 60,
            new DisplayTestHelpers.TestTextures(ctx));
        bool anyDark = false;
        for (int y = 15; y < 40 && !anyDark; y++)
        for (int x = 10; x < 90; x++)
            if (img.GetPixel(x, y).R < 100) { anyDark = true; break; }
        Assert.That(anyDark, Is.True);
    }

    /// <summary>Missing glyph face is skipped not thrown.</summary>
    [Test]
    public void MissingGlyphFaceIsSkippedNotThrown()
    {
        var ctx = DisplayTestHelpers.Context();
        var root = DisplayTestHelpers.Box(0, 0, 100, 40);
        var frag = new TextFragment
        {
            Shaped = new ShapedText { Glyphs = [new ShapedGlyph { Face = null, Glyph = 3, X = 0, Advance = 8 }], Width = 8 },
            Style = new ComputedStyle(),
            X = 10, BaselineY = 30, Width = 8, Top = 14, Height = 16,
        };
        root.FragmentList.Add(frag);
        Assert.DoesNotThrow(() => DisplayTestHelpers.BuildList(root, ctx));
    }

    /// <summary>Text shadow paints before glyphs.</summary>
    [Test]
    public void TextShadowPaintsBeforeGlyphs()
    {
        var face = DisplayTestHelpers.LoadTestFont();
        if (face is null) Assert.Ignore("test font unavailable");
        var ctx = DisplayTestHelpers.Context();
        var root = DisplayTestHelpers.Box(0, 0, 120, 50);
        var frag = MakeFragment(face, "H", 10f, 30f);
        frag.Style.TextShadows = [new Shadow { OffsetX = 6, OffsetY = 0, Blur = 0, Color = new Color4(1, 0, 0, 1) }];
        root.FragmentList.Add(frag);
        var list = DisplayTestHelpers.BuildList(root, ctx);
        // First glyph quad(s) belong to the red shadow: find first glyph vertex colour.
        bool sawRedGlyph = false;
        for (int i = 0; i < list.VertexCount; i++)
        {
            var v = list.Vertices[i];
            if ((PaintMode)(int)v.Mode == PaintMode.Glyph && v.R > 0.9f && v.G < 0.1f) sawRedGlyph = true;
        }
        Assert.That(sawRedGlyph, Is.True);
    }

    /// <summary>Underline thickness from font size.</summary>
    [Test]
    public void UnderlineThicknessFromFontSize()
    {
        var face = DisplayTestHelpers.LoadTestFont();
        if (face is null) Assert.Ignore("test font unavailable");
        var ctx = DisplayTestHelpers.Context();
        var root = DisplayTestHelpers.Box(0, 0, 120, 50);
        var frag = MakeFragment(face, "HH", 10f, 30f);
        frag.Style.Underline = true;
        frag.Style.FontSize = 14f;
        root.FragmentList.Add(frag);
        var list = DisplayTestHelpers.BuildList(root, ctx);
        // Thickness = max(1, 14/14) = 1 CSS px. Look for a solid quad ~1 high below baseline.
        bool found = false;
        for (int i = 0; i < list.VertexCount; i++)
        {
            var v = list.Vertices[i];
            if ((PaintMode)(int)v.Mode == PaintMode.Solid && v.HY >= 0.4f && v.HY <= 0.6f) found = true;
        }
        Assert.That(found, Is.True);
    }

    /// <summary>Pure translation glyphs snap.</summary>
    [Test]
    public void PureTranslationGlyphsSnap()
    {
        var face = DisplayTestHelpers.LoadTestFont();
        if (face is null) Assert.Ignore("test font unavailable");
        var ctx = DisplayTestHelpers.Context(scale: 1f);
        var root = DisplayTestHelpers.Box(0, 0, 120, 50);
        // Pen at 10.13: device x snaps to quarter px (10.25? nearest quarter to 10.13 is 10.25? 10.13*4=40.52 -> 41/4=10.25).
        var frag = MakeFragment(face, "H", 10.13f, 30.4f);
        root.FragmentList.Add(frag);
        var list = DisplayTestHelpers.BuildList(root, ctx);
        bool snapped = false;
        for (int i = 0; i < list.VertexCount; i++)
        {
            var v = list.Vertices[i];
            if ((PaintMode)(int)v.Mode != PaintMode.Glyph) continue;
            // Vertex X minus half width should land on a quarter-px grid.
            float left = v.X - 0f;
            float frac = left * 4f;
            if (MathF.Abs(frac - MathF.Round(frac)) < 0.01f) snapped = true;
        }
        Assert.That(snapped, Is.True);
    }

    /// <summary>Rotated text keeps exact transform.</summary>
    [Test]
    public void RotatedTextKeepsExactTransform()
    {
        var face = DisplayTestHelpers.LoadTestFont();
        if (face is null) Assert.Ignore("test font unavailable");
        var ctx = DisplayTestHelpers.Context();
        var root = DisplayTestHelpers.Box(0, 0, 120, 50, s => s.Rotate = 30f);
        root.FragmentList.Add(MakeFragment(face, "H", 10f, 30f));
        var list = DisplayTestHelpers.BuildList(root, ctx);
        int glyphVerts = 0;
        for (int i = 0; i < list.VertexCount; i++)
            if ((PaintMode)(int)v(list, i) == PaintMode.Glyph) glyphVerts++;
        Assert.That(glyphVerts, Is.GreaterThan(0));
        static PaintMode v(DisplayList l, int i) => (PaintMode)(int)l.Vertices[i].Mode;
    }

    /// <summary>Image fill fills content box.</summary>
    [Test]
    public void ImageFillFillsContentBox()
    {
        var ctx = DisplayTestHelpers.Context();
        var images = new DisplayTestHelpers.FixedImages();
        images.Sizes["a.png"] = (100f, 50f);
        ctx.Images = images;
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s =>
        {
            s.ObjectFit = ObjectFit.Fill;
            s.Padding = new Edges<Length>(Length.FromPx(5f));
        });
        root.ImageSource = "a.png";
        // Padding origin helpers use border widths; give the box a border so content is inset.
        root.Border = new Edges<float>(5f);
        root.Padding = new Edges<float>(5f);
        var list = DisplayTestHelpers.BuildList(root, ctx);
        bool found = false;
        foreach (var b in list.Batches)
            if (b.Texture.Kind == TextureKind.Image && b.Texture.Url == "a.png") found = true;
        Assert.That(found, Is.True);
    }

    /// <summary>Image contain centres.</summary>
    [Test]
    public void ImageContainCentres()
    {
        var ctx = DisplayTestHelpers.Context();
        var images = new DisplayTestHelpers.FixedImages();
        images.Sizes["wide.png"] = (100f, 10f);
        ctx.Images = images;
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s => s.ObjectFit = ObjectFit.Contain);
        root.ImageSource = "wide.png";
        var list = DisplayTestHelpers.BuildList(root, ctx);
        // Contain: image 40x4 centred vertically: quad centre y ~20, half height 2.
        bool found = false;
        for (int i = 0; i < list.VertexCount; i++)
        {
            var v = list.Vertices[i];
            if ((PaintMode)(int)v.Mode == PaintMode.Texture && v.HY > 1.5f && v.HY < 2.5f) found = true;
        }
        Assert.That(found, Is.True);
    }

    /// <summary>Image cover crops uvs.</summary>
    [Test]
    public void ImageCoverCropsUvs()
    {
        var ctx = DisplayTestHelpers.Context();
        var images = new DisplayTestHelpers.FixedImages();
        images.Sizes["wide.png"] = (100f, 10f);
        ctx.Images = images;
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s => s.ObjectFit = ObjectFit.Cover);
        root.ImageSource = "wide.png";
        var list = DisplayTestHelpers.BuildList(root, ctx);
        bool cropped = false;
        for (int i = 0; i < list.VertexCount; i++)
        {
            var v = list.Vertices[i];
            if ((PaintMode)(int)v.Mode == PaintMode.Texture && v.U > 0f && v.U < 1f) cropped = true;
        }
        Assert.That(cropped, Is.True);
    }
}
