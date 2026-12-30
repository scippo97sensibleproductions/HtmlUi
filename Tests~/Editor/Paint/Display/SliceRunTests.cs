using System.Collections.Generic;
using HtmlUi.Css;
using HtmlUi.Paint;
using NUnit.Framework;

namespace HtmlUi.Tests.Paint.Display;

/// <summary>How tiles of a border image fill one side.</summary>
internal sealed class SliceRunTests
{
    private static SliceRun Run(BorderImageRepeat repeat, float length, float tile)
        => SliceRun.Of(repeat, 10f, 10f + length, tile, new SliceSource(4f, 12f, 1f), 0f, 1000f);

    private static List<SlicePiece> Pieces(SliceRun run)
    {
        var pieces = new List<SlicePiece>();
        for (int i = 0; i < run.PieceCount; i++) if (run.TryGetPiece(i, out var piece)) pieces.Add(piece);
        return pieces;
    }

    [TestCase(BorderImageRepeat.Stretch, 100f, 30f, 1, 100f, 10f)]
    [TestCase(BorderImageRepeat.Round, 100f, 30f, 3, 33.3333f, 10f)]
    [TestCase(BorderImageRepeat.Round, 100f, 40f, 3, 33.3333f, 10f)]
    [TestCase(BorderImageRepeat.Round, 10f, 40f, 1, 10f, 10f)]
    [TestCase(BorderImageRepeat.Repeat, 100f, 30f, 5, 30f, -15f)]
    [TestCase(BorderImageRepeat.Repeat, 90f, 30f, 3, 30f, 10f)]
    [TestCase(BorderImageRepeat.Repeat, 10f, 30f, 1, 30f, 0f)]
    [TestCase(BorderImageRepeat.Space, 100f, 30f, 3, 30f, 12.5f)]
    public void TilesFollowTheKeyword(BorderImageRepeat repeat, float length, float tile, int count, float size, float first)
    {
        var run = Run(repeat, length, tile);
        Assert.AreEqual(count, run.Count);
        Assert.AreEqual(size, run.Tile, 0.001f);
        Assert.AreEqual(first, run.First, 0.001f);
    }

    [Test] public void SpaceDrawsNothingWhenNoTileFits() => Assert.AreEqual(0, Run(BorderImageRepeat.Space, 20f, 30f).Count);

    /// <summary>Equal floats, not nearly equal ones: a pixel centre can lie on the edge.</summary>
    [Test] public void PiecesTouchExactlyAndNeverLeaveTheirSlice([Values(BorderImageRepeat.Stretch, BorderImageRepeat.Repeat, BorderImageRepeat.Round)] BorderImageRepeat repeat,
        [Values(100f, 77.734375f, 3.5f)] float length, [Values(30f, 7.77f, 0.9f)] float tile)
    {
        float at = 10f;
        foreach (var piece in Pieces(Run(repeat, length, tile)))
        {
            Assert.AreEqual(at, piece.From);
            Assert.AreEqual(piece.To, piece.From + (piece.To - piece.From));
            Assert.That(piece.U0, Is.InRange(4.49f, 11.51f));
            Assert.That(piece.U1, Is.InRange(4.49f, 11.51f));
            at = piece.To;
        }
        Assert.AreEqual(10f + length, at);
    }

    [Test] public void TheNumberOfTilesIsLimited()
    {
        var run = Run(BorderImageRepeat.Repeat, 1000f, 0.001f);
        Assert.AreEqual(SliceRun.MaxTiles, run.Count);
        Assert.AreEqual(1000f, run.Tile * run.Count, 0.01f);
    }
}
