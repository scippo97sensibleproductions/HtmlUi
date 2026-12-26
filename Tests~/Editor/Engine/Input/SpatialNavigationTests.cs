using System;
using System.Collections.Generic;
using NUnit.Framework;
using HtmlUi.Engine;
using HtmlUi.Paint;

namespace HtmlUi.Tests.Engine;

/// <summary>Picks the spatially nearest element in each direction.</summary>
[TestFixture]
public sealed class SpatialNavigationTests
{
    /// <summary>R.</summary>
    private static PageRect R(float x, float y, float w, float h) => new(x, y, w, h);

    /// <summary>Nearest right chooses nearest and skips left.</summary>
    [Test]
    public void Nearest_Right_ChoosesNearestAndSkipsLeft()
    {
        // from centre (50,50); a is 0 ahead (gap 10), b is 100 ahead (gap 110).
        var from = R(0, 0, 100, 100);
        PageRect[] c = [R(100, 0, 100, 100), R(200, 0, 100, 100), R(-150, 0, 100, 100)];
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Right), Is.EqualTo(0));
    }

    /// <summary>Nearest right asymmetric overlap wins over diagonal.</summary>
    [Test]
    public void Nearest_Right_AsymmetricOverlapWinsOverDiagonal()
    {
        // a (overlapping in y): along 60, across 0 -> 60. b (diagonal): along 30, across 100 -> 230.
        // The overlapping tile wins even though the diagonal one starts nearer.
        var from = R(0, 0, 100, 100);
        PageRect[] c = [R(160, 0, 100, 100), R(130, 200, 100, 100)];
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Right), Is.EqualTo(0));
    }

    /// <summary>Nearest right big tile beats column of small tiles.</summary>
    [Test]
    public void Nearest_Right_BigTileBeatsColumnOfSmallTiles()
    {
        // big tile: along 0, across 0 -> 0. Every small tile: across >= 100 -> >= 200.
        var from = R(200, 200, 100, 300);
        PageRect[] c = [R(0, 200, 200, 300), R(300, 200, 60, 60), R(300, 320, 60, 60), R(300, 440, 60, 60)];
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Left), Is.EqualTo(0));
    }

    /// <summary>Nearest left chooses nearest left tile.</summary>
    [Test]
    public void Nearest_Left_ChoosesNearestLeftTile()
    {
        // from centre x 250; near tile centre 150 (gap 0), far centre 50 (gap 100).
        var from = R(200, 0, 100, 100);
        PageRect[] c = [R(100, 0, 100, 100), R(0, 0, 100, 100), R(300, 0, 100, 100)];
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Left), Is.EqualTo(0));
    }

    /// <summary>Nearest down chooses nearest below.</summary>
    [Test]
    public void Nearest_Down_ChoosesNearestBelow()
    {
        var from = R(0, 0, 100, 50);
        PageRect[] c = [R(0, 150, 100, 50), R(0, 60, 100, 50), R(0, -100, 100, 50)];
        // index1 centre 85 vs 25: +60; index0: +150. index1 nearer.
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Down), Is.EqualTo(1));
    }

    /// <summary>Nearest up chooses nearest above.</summary>
    [Test]
    public void Nearest_Up_ChoosesNearestAbove()
    {
        var from = R(0, 300, 100, 100);
        PageRect[] c = [R(0, 250, 100, 100), R(0, 0, 100, 100), R(0, 500, 100, 100)];
        // index0 centre 300 vs 350 -50; index1 centre 50 -300. index0 nearer.
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Up), Is.EqualTo(0));
    }

    /// <summary>Nearest right horizontal and vertical axes differ.</summary>
    [Test]
    public void Nearest_Right_HorizontalAndVerticalAxesDiffer()
    {
        // tall from: crossing to candidate 0 (far right, overlapping) scores 200; candidate 1 (offset vertically, near) scores along 10 -> wins right.
        // Same layout looking down: candidate 1 is overlapping in x and only 20 below; candidate 0 is 250 below; candidate 1 also wins, but via different gaps.
        var from = R(0, 0, 50, 400);
        PageRect[] c = [R(300, 0, 50, 50), R(60, 180, 50, 50)];
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Right), Is.EqualTo(1));
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Down), Is.EqualTo(1));
    }

    /// <summary>Nearest down asymmetric gap uses x not y.</summary>
    [Test]
    public void Nearest_Down_AsymmetricGapUsesXNotY()
    {
        // from occupies x 0..100, y 0..100.
        // a starts 10 right of from and 30 below: right score = along 10 + 2*30 = 70;
        // down score = along 30 + 2*10 = 50.
        // b starts 40 below, overlapping in x: right score = 0 + 2*40 = 80; down score = 40.
        // So right prefers a (70 < 80) while down prefers b (40 < 50): swapping the axes would flip both.
        var from = R(0, 0, 100, 100);
        PageRect[] c = [R(110, 130, 100, 100), R(0, 140, 100, 100)];
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Right), Is.EqualTo(0));
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Down), Is.EqualTo(1));
    }

    /// <summary>Nearest tie smallest cross offset wins.</summary>
    [Test]
    public void Nearest_Tie_SmallestCrossOffsetWins()
    {
        // Both along 0, across 0 (touching/overlap). Centre y offsets: idx0 +50, idx1 -10 => idx1.
        var from = R(0, 0, 100, 100);
        PageRect[] c = [R(100, 50, 100, 100), R(100, -40, 100, 100)];
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Right), Is.EqualTo(1));
    }

    /// <summary>Nearest tie lower index wins.</summary>
    [Test]
    public void Nearest_Tie_LowerIndexWins()
    {
        // Identical centres offsets and scores; earliest listed wins.
        var from = R(0, 0, 100, 100);
        PageRect[] c = [R(100, 0, 100, 100), R(100, 0, 100, 100)];
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Right), Is.EqualTo(0));
    }

    /// <summary>Nearest tie on score smaller across centre wins.</summary>
    [Test]
    public void Nearest_TieOnScore_SmallerAcrossCentreWins()
    {
        // a: along 0, across 10 -> 20. b: along 20, across 0 -> 20. Score tie.
        // a centre offset y = 60 (centre 110 vs 50); b offset 0 => b wins.
        var from = R(0, 0, 100, 100);
        PageRect[] c = [R(100, 110, 100, 100), R(120, 0, 100, 100)];
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Right), Is.EqualTo(1));
    }

    /// <summary>Nearest one pixel rule below one is excluded.</summary>
    [Test]
    public void Nearest_OnePixelRule_BelowOneIsExcluded()
    {
        var from = R(0, 0, 100, 100); // centre 50
        PageRect[] c = [R(100, 0, 1, 100)]; // centre 100.5 => +50.5, counts
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Right), Is.EqualTo(0));
        // candidate centre 50.5 => +0.5 < 1, excluded
        PageRect[] d = [R(50, 0, 1, 100)];
        Assert.That(SpatialNavigation.Nearest(from, d, NavDirection.Right), Is.EqualTo(-1));
    }

    /// <summary>Nearest exact one pixel counts.</summary>
    [Test]
    public void Nearest_ExactOnePixelCounts()
    {
        var from = R(0, 0, 100, 100); // centre 50
        PageRect[] c = [R(50, 0, 2, 100)]; // centre 51 => exactly +1, counts
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Right), Is.EqualTo(0));
        // exactly 1 less on the left: centre 49 => -1 exactly, counts leftward
        PageRect[] d = [R(48, 0, 2, 100)]; // centre 49
        Assert.That(SpatialNavigation.Nearest(from, d, NavDirection.Left), Is.EqualTo(0));
    }

    /// <summary>Nearest same centre never returned.</summary>
    [Test]
    public void Nearest_SameCentreNeverReturned()
    {
        var from = R(0, 0, 100, 100);
        PageRect[] c = [R(0, 0, 100, 100)];
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Right), Is.EqualTo(-1));
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Left), Is.EqualTo(-1));
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Down), Is.EqualTo(-1));
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Up), Is.EqualTo(-1));
    }

    /// <summary>Nearest no candidates returns minus one.</summary>
    [Test]
    public void Nearest_NoCandidates_ReturnsMinusOne()
    {
        var from = R(0, 0, 100, 100);
        Assert.That(SpatialNavigation.Nearest(from, [], NavDirection.Right), Is.EqualTo(-1));
        Assert.That(SpatialNavigation.Nearest(from, null, NavDirection.Right), Is.EqualTo(-1));
    }

    /// <summary>Nearest na n and infinity are skipped.</summary>
    [Test]
    public void Nearest_NaNAndInfinityAreSkipped()
    {
        var from = R(0, 0, 100, 100);
        PageRect[] c =
        [
            new PageRect(float.NaN, 0, 100, 100),
            new PageRect(100, float.PositiveInfinity, 100, 100),
            new PageRect(100, 0, float.NaN, 100),
            new PageRect(100, 0, 100, float.NegativeInfinity),
            R(100, 0, 100, 100),
        ];
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Right), Is.EqualTo(4));
    }

    /// <summary>Nearest non finite from returns minus one.</summary>
    [Test]
    public void Nearest_NonFiniteFrom_ReturnsMinusOne()
    {
        PageRect[] c = [R(100, 0, 100, 100)];
        Assert.That(SpatialNavigation.Nearest(new PageRect(float.NaN, 0, 100, 100), c, NavDirection.Right), Is.EqualTo(-1));
        Assert.That(SpatialNavigation.Nearest(new PageRect(0, 0, float.PositiveInfinity, 100), c, NavDirection.Right), Is.EqualTo(-1));
    }

    /// <summary>Nearest huge finite values do not throw.</summary>
    [Test]
    public void Nearest_HugeFiniteValuesDoNotThrow()
    {
        var from = R(-1e9f, -1e9f, 100, 100);
        PageRect[] c = [R(1e9f, 0, 100, 100), R(0, 0, 100, 100)];
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Right), Is.EqualTo(1));
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Down), Is.EqualTo(1));
    }

    /// <summary>Nearest negative sizes do not throw and follow formula.</summary>
    [Test]
    public void Nearest_NegativeSizesDoNotThrowAndFollowFormula()
    {
        // Negative width: centre = X + W/2 = 200 - 50 = 150, from centre 50 => ahead. Right edge = 100.
        // along = candidate.X - from.Right = 200 - 100 = 100.
        var from = R(0, 0, 100, 100);
        PageRect[] c = [new PageRect(200, 0, -100, 100), R(100, 0, 100, 100)];
        // second: along 0, across 0 -> wins.
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Right), Is.EqualTo(1));
    }

    /// <summary>Nearest invalid direction returns minus one.</summary>
    [Test]
    public void Nearest_InvalidDirectionReturnsMinusOne()
    {
        var from = R(0, 0, 100, 100);
        PageRect[] c = [R(100, 0, 100, 100)];
        Assert.That(SpatialNavigation.Nearest(from, c, (NavDirection)99), Is.EqualTo(-1));
        Assert.That(SpatialNavigation.Nearest(from, c, (NavDirection)(-1)), Is.EqualTo(-1));
    }

    /// <summary>Nearest overlapping candidate ahead has zero along.</summary>
    [Test]
    public void Nearest_OverlappingCandidateAheadHasZeroAlong()
    {
        // Candidate overlaps from (its left inside from) but centre is ahead: along clamps to 0.
        var from = R(0, 0, 100, 100);
        PageRect[] c = [R(50, 0, 100, 100), R(150, 0, 100, 100)];
        // idx0 centre 100 vs 50 ahead, along max(0, 50-100)=0, across 0 => 0 wins.
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Right), Is.EqualTo(0));
    }

    /// <summary>Seeded fuzz: nearest Result Is In Direction Or Minus One - never throws and stays bounded.</summary>
    [Test]
    public void Nearest_SeededFuzz_ResultIsInDirectionOrMinusOne()
    {
        var random = new Random(20261223);
        var from = R(400, 400, 200, 120);
        for (int trial = 0; trial < 400; trial++)
        {
            int count = random.Next(0, 24);
            var c = new List<PageRect>(count);
            for (int i = 0; i < count; i++)
            {
                float x = random.Next(-200, 1200);
                float y = random.Next(-200, 1200);
                float w = random.Next(0, 300);
                float h = random.Next(0, 300);
                if (trial % 7 == 0 && i == 0) x = float.NaN;
                if (trial % 11 == 0 && i == 0) w = float.PositiveInfinity;
                c.Add(R(x, y, w, h));
            }

            foreach (NavDirection dir in new[] { NavDirection.Left, NavDirection.Right, NavDirection.Up, NavDirection.Down })
            {
                int result = SpatialNavigation.Nearest(from, c, dir);
                Assert.That(result, Is.InRange(-1, c.Count - 1));
                if (result < 0) continue;
                PageRect winner = c[result];
                Assert.That(float.IsFinite(winner.X) && float.IsFinite(winner.Y) && float.IsFinite(winner.Width) && float.IsFinite(winner.Height), Is.True);
                double advance = dir switch
                {
                    NavDirection.Right => winner.CenterX - from.CenterX,
                    NavDirection.Left => from.CenterX - winner.CenterX,
                    NavDirection.Down => winner.CenterY - from.CenterY,
                    _ => from.CenterY - winner.CenterY,
                };
                Assert.That(advance, Is.GreaterThanOrEqualTo(1.0), $"trial {trial} dir {dir}");
            }
        }
    }

    /// <summary>Load test five thousand candidates completes.</summary>
    [Test]
    public void LoadTest_FiveThousandCandidates_Completes()
    {
        var from = R(0, 0, 100, 100);
        var c = new List<PageRect>(5000);
        for (int i = 0; i < 5000; i++) c.Add(R(200 + i * 10, (i % 50) * 20, 50, 50));
        int result = SpatialNavigation.Nearest(from, c, NavDirection.Right);
        Assert.That(result, Is.InRange(0, 4999));
        // nearest by score: i=0 at x200,y0: along 100, across 0 (y 0..50 overlaps 0..100) -> 100, minimal along.
        Assert.That(result, Is.EqualTo(0));
        Assert.That(SpatialNavigation.Nearest(from, c, NavDirection.Left), Is.EqualTo(-1));
    }
}
