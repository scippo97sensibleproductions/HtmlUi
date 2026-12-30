using HtmlUi.Css;
using HtmlUi.Paint;
using NUnit.Framework;

namespace HtmlUi.Tests.Paint.Display;

/// <summary>Background layers: gradients, tiles, positions, masks and image layers.</summary>
[TestFixture]
internal sealed class PaintBackgroundTests
{
    /// <summary>Gradient layer paints left to right.</summary>
    [Test]
    public void GradientLayerPaintsLeftToRight()
    {
        var ctx = DisplayTestHelpers.Context();
        var root = DisplayTestHelpers.Box(0, 0, 40, 20, s =>
        {
            s.Backgrounds = [new BackgroundLayer { Image = DisplayTestHelpers.Linear(90f, Color4.Black, Color4.White) }];
        });
        var img = DisplayTestHelpers.RenderBox(root, ctx, 50, 30,
            new DisplayTestHelpers.TestTextures(ctx));
        Assert.That(DisplayTestHelpers.Px(img, 2, 10).R, Is.LessThan(40));
        Assert.That(DisplayTestHelpers.Px(img, 37, 10).R, Is.GreaterThan(215));
    }

    /// <summary>Gradient vertical direction.</summary>
    [Test]
    public void GradientVerticalDirection()
    {
        var ctx = DisplayTestHelpers.Context();
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s =>
        {
            s.Backgrounds = [new BackgroundLayer { Image = DisplayTestHelpers.Linear(0f, Color4.Black, Color4.White) }];
        });
        var img = DisplayTestHelpers.RenderBox(root, ctx, 50, 50, new DisplayTestHelpers.TestTextures(ctx));
        // 0deg = to top: black at bottom, white at top.
        Assert.That(DisplayTestHelpers.Px(img, 20, 2).R, Is.GreaterThan(215));
        Assert.That(DisplayTestHelpers.Px(img, 20, 37).R, Is.LessThan(40));
    }

    /// <summary>Moving background position keeps baked id.</summary>
    [Test]
    public void MovingBackgroundPositionKeepsBakedId()
    {
        var ctx = DisplayTestHelpers.Context();
        var grad = DisplayTestHelpers.Linear(90f, Color4.Black, Color4.White);
        var layer = new BackgroundLayer { Image = grad, SizeMode = BackgroundSizeMode.Explicit, SizeX = Length.FromPx(20f), SizeY = Length.FromPx(20f) };
        var root = DisplayTestHelpers.Box(0, 0, 40, 20, s => s.Backgrounds = [layer]);
        var l1 = DisplayTestHelpers.BuildList(root, ctx);
        int id1 = -1;
        foreach (var b in l1.Batches) if (b.Texture.Kind == TextureKind.Baked) id1 = b.Texture.Id;
        root.Style.Backgrounds = [layer with { PositionX = Length.FromPx(7f) }];
        var l2 = DisplayTestHelpers.BuildList(root, ctx);
        int id2 = -1;
        foreach (var b in l2.Batches) if (b.Texture.Kind == TextureKind.Baked) id2 = b.Texture.Id;
        Assert.That(id1, Is.GreaterThan(0));
        Assert.That(id2, Is.EqualTo(id1));
    }

    /// <summary>Percent position uses box minus tile.</summary>
    [Test]
    public void PercentPositionUsesBoxMinusTile()
    {
        // Box 100 wide, tile 40: 50% position = (100-40)*0.5 = 30.
        var ctx = DisplayTestHelpers.Context();
        var layer = new BackgroundLayer
        {
            Image = DisplayTestHelpers.Linear(90f, Color4.Black, Color4.White),
            SizeMode = BackgroundSizeMode.Explicit,
            SizeX = Length.FromPx(40f),
            SizeY = Length.FromPx(20f),
            PositionX = Length.FromPercent(50f),
            PositionY = Length.FromPercent(0f),
            RepeatX = BackgroundRepeat.NoRepeat,
            RepeatY = BackgroundRepeat.NoRepeat,
        };
        var root = DisplayTestHelpers.Box(0, 0, 100, 20, s => s.Backgrounds = [layer]);
        var list = DisplayTestHelpers.BuildList(root, ctx);
        // No-repeat cuts the quad to the tile: its left edge is at x=30 with U=0.
        bool found = false;
        for (int i = 0; i < list.VertexCount; i++)
        {
            if (list.Vertices[i].X > 28f && list.Vertices[i].X < 32f
                && list.Vertices[i].U > -0.05f && list.Vertices[i].U < 0.05f) found = true;
        }
        Assert.That(found, Is.True);
    }

    /// <summary>Checker tile hits texel centres.</summary>
    [Test]
    public void CheckerTileHitsTexelCentres()
    {
        // 12x12 conic checker baked as a tile over a 36x12 box with repeat.
        var ctx = DisplayTestHelpers.Context();
        var layer = new BackgroundLayer
        {
            Image = DisplayTestHelpers.Checker(),
            SizeMode = BackgroundSizeMode.Explicit,
            SizeX = Length.FromPx(12f),
            SizeY = Length.FromPx(12f),
            RepeatX = BackgroundRepeat.Repeat,
            RepeatY = BackgroundRepeat.Repeat,
        };
        var root = DisplayTestHelpers.Box(0, 0, 36, 12, s => s.Backgrounds = [layer]);
        var img = DisplayTestHelpers.RenderBox(root, ctx, 40, 16, new DisplayTestHelpers.TestTextures(ctx));
        // TR quadrant of first tile opaque (dark? checker is white on white backdrop -> use alpha check via black box under).
        var ctx2 = DisplayTestHelpers.Context();
        var root2 = DisplayTestHelpers.Box(0, 0, 36, 12, s =>
        {
            s.BackgroundColor = Color4.Black;
            s.Backgrounds = [layer];
        });
        var img2 = DisplayTestHelpers.RenderBox(root2, ctx2, 40, 16, new DisplayTestHelpers.TestTextures(ctx2));
        Assert.That(DisplayTestHelpers.Px(img2, 9, 2).R, Is.GreaterThan(200), "TR opaque white");
        Assert.That(DisplayTestHelpers.Px(img2, 2, 2).R, Is.LessThan(60), "TL transparent shows black");
        Assert.That(DisplayTestHelpers.Px(img2, 21, 2).R, Is.GreaterThan(200), "second tile repeats");
    }

    /// <summary>Gradient mask applies to background.</summary>
    [Test]
    public void GradientMaskAppliesToBackground()
    {
        var ctx = DisplayTestHelpers.Context();
        var mask = DisplayTestHelpers.Linear(90f, new Color4(0, 0, 0, 0), new Color4(0, 0, 0, 1));
        var root = DisplayTestHelpers.Box(0, 0, 40, 20, s =>
        {
            s.BackgroundColor = new Color4(1, 0, 0, 1);
            s.Masks = [new MaskLayer { Image = mask }];
        });
        var img = DisplayTestHelpers.RenderBox(root, ctx, 50, 30, new DisplayTestHelpers.TestTextures(ctx));
        // Baked texture w=40 strip: left texel alpha ~6 (t=0.0125), right ~249.
        // Left: red barely shows over white -> still bright. Right: solid red.
        Assert.That(DisplayTestHelpers.Px(img, 37, 10).G, Is.LessThan(40), "right opaque red shows");
        Assert.That(DisplayTestHelpers.Px(img, 2, 10).G, Is.GreaterThan(180), "left masked out shows backdrop");
    }

    /// <summary>URL layer uses image texture.</summary>
    [Test]
    public void UrlLayerUsesImageTexture()
    {
        var ctx = DisplayTestHelpers.Context();
        var images = new DisplayTestHelpers.FixedImages();
        images.Sizes["pic"] = (10f, 10f);
        ctx.Images = images;
        var layer = new BackgroundLayer { Image = new UrlImage("pic") };
        var root = DisplayTestHelpers.Box(0, 0, 40, 20, s => s.Backgrounds = [layer]);
        var list = DisplayTestHelpers.BuildList(root, ctx);
        bool found = false;
        foreach (var b in list.Batches)
            if (b.Texture.Kind == TextureKind.Image && b.Texture.Address == "pic") found = true;
        Assert.That(found, Is.True);
    }

    /// <summary>Background paints under border.</summary>
    [Test]
    public void BackgroundPaintsUnderBorder()
    {
        var ctx = DisplayTestHelpers.Context();
        var root = DisplayTestHelpers.Box(0, 0, 40, 40, s =>
        {
            s.BackgroundColor = new Color4(1, 0, 0, 1);
            s.BorderWidth = new Edges<float>(8f);
            s.BorderStyle = new Edges<BorderStyle>(BorderStyle.Solid);
            s.BorderColor = new Edges<Color4>(new Color4(0, 0, 1, 1));
        });
        var img = DisplayTestHelpers.RenderBox(root, ctx, 50, 50);
        Assert.That(DisplayTestHelpers.Px(img, 4, 20).B, Is.GreaterThan(240), "border over background");
        Assert.That(DisplayTestHelpers.Px(img, 20, 20).R, Is.GreaterThan(240), "background inside");
    }

    /// <summary>Later layer behind earlier.</summary>
    [Test]
    public void LaterLayerBehindEarlier()
    {
        // Backgrounds[0] is on top. Red on top of blue -> red shows.
        var ctx = DisplayTestHelpers.Context();
        var root = DisplayTestHelpers.Box(0, 0, 40, 20, s =>
        {
            s.Backgrounds =
            [
                new BackgroundLayer { Image = DisplayTestHelpers.Linear(90f, new Color4(1, 0, 0, 1), new Color4(1, 0, 0, 1)) },
                new BackgroundLayer { Image = DisplayTestHelpers.Linear(90f, new Color4(0, 0, 1, 1), new Color4(0, 0, 1, 1)) },
            ];
        });
        var img = DisplayTestHelpers.RenderBox(root, ctx, 50, 30, new DisplayTestHelpers.TestTextures(ctx));
        Assert.That(DisplayTestHelpers.Px(img, 20, 10).R, Is.GreaterThan(240));
        Assert.That(DisplayTestHelpers.Px(img, 20, 10).B, Is.LessThan(15));
    }

    /// <summary>A mask belongs to the border box, whatever it cuts and however the background is tiled.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public void AMaskCoversTheBorderBoxAndEveryTile(bool isTiled)
    {
        var red = new Color4(1, 0, 0, 1);
        var context = DisplayTestHelpers.Context();
        var root = DisplayTestHelpers.Box(0, 0, 60, 20, s =>
        {
            s.Backgrounds = [new BackgroundLayer
            {
                Image = DisplayTestHelpers.Linear(90f, red, red),
                SizeMode = isTiled ? BackgroundSizeMode.Explicit : BackgroundSizeMode.Auto,
                SizeX = Length.FromPx(8f), SizeY = Length.FromPx(8f),
            }];
            s.Masks = [new MaskLayer { Image = new LinearGradient { AngleDeg = 90f, Stops =
                [new GradientStop(Color4.Black, Length.FromPercent(50f)), new GradientStop(new Color4(0, 0, 0, 0), Length.FromPercent(50f))] } }];
        });
        root.Border = new Edges<float>(0f, 0f, 0f, 20f);
        var image = DisplayTestHelpers.RenderBox(root, context, 60, 20, new DisplayTestHelpers.TestTextures(context));
        Assert.That(DisplayTestHelpers.Px(image, 27, 10).G, Is.LessThan(40), "Left of the middle of the border box.");
        Assert.That(DisplayTestHelpers.Px(image, 33, 10).G, Is.GreaterThan(200), "Right of it.");
    }
}
