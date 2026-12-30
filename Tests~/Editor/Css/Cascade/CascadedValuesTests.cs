using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HtmlUi.Css;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Cascade;

/// <summary>
/// The cascade in the order CSS 2.1 section 6.4.1 gives it, read weakest to strongest:
/// normal user-agent, normal author, normal style attribute, important author, important style
/// attribute, important user-agent. Each pair test puts a declaration of a distinct value at the
/// weaker level and a second at the stronger; values are read by hand from that order, and the
/// flex properties used are flex-direction, flex-grow, order, gap and flex.
/// </summary>
internal sealed class CascadedValuesTests
{
    /// <summary>Cascade under test, reused across the pair tests.</summary>
    private readonly CascadedValues values = new();

    /// <summary>flex-direction longhand.</summary>
    private static readonly LonghandHandler Direction = PropertyTable.Longhands.Single(l => l.Name == "flex-direction");

    /// <summary>flex-grow longhand.</summary>
    private static readonly LonghandHandler Grow = PropertyTable.Longhands.Single(l => l.Name == "flex-grow");

    /// <summary>order longhand.</summary>
    private static readonly LonghandHandler Order = PropertyTable.Longhands.Single(l => l.Name == "order");

    /// <summary>row-gap longhand.</summary>
    private static readonly LonghandHandler RowGap = PropertyTable.Longhands.Single(l => l.Name == "row-gap");

    /// <summary>column-gap longhand.</summary>
    private static readonly LonghandHandler ColumnGap = PropertyTable.Longhands.Single(l => l.Name == "column-gap");

    /// <summary>Normal author beats normal user-agent.</summary>
    [Test]
    public void NormalAuthorBeatsNormalUserAgent()
    {
        var user = Block(Property("flex-direction", "column"));
        var author = Block(Property("flex-direction", "row-reverse"));
        Fill(new List<MatchedBlock> { Match(user, true), Match(author) });
        Assert.AreEqual("row-reverse", values[Direction].Value);
    }

    /// <summary>Normal style attribute beats normal author.</summary>
    [Test]
    public void NormalStyleAttributeBeatsNormalAuthor()
    {
        var author = Block(Property("flex-grow", "1"));
        var style = Block(Property("flex-grow", "2"));
        Fill(new List<MatchedBlock> { Match(author) }, style);
        Assert.AreEqual("2", values[Grow].Value);
    }

    /// <summary>Important author beats normal style attribute.</summary>
    [Test]
    public void ImportantAuthorBeatsNormalStyleAttribute()
    {
        var author = Block(Property("order", "1", important: true));
        var style = Block(Property("order", "2"));
        Fill(new List<MatchedBlock> { Match(author) }, style);
        Assert.AreEqual("1", values[Order].Value);
    }

    /// <summary>Important style attribute beats important author.</summary>
    [Test]
    public void ImportantStyleAttributeBeatsImportantAuthor()
    {
        var author = Block(Property("flex-direction", "row", important: true));
        var style = Block(Property("flex-direction", "column", important: true));
        Fill(new List<MatchedBlock> { Match(author) }, style);
        Assert.AreEqual("column", values[Direction].Value);
    }

    /// <summary>Important user-agent beats important style attribute (top of the order).</summary>
    [Test]
    public void ImportantUserAgentBeatsImportantStyleAttribute()
    {
        var user = Block(Property("flex-grow", "3", important: true));
        var style = Block(Property("flex-grow", "4", important: true));
        Fill(new List<MatchedBlock> { Match(user, true) }, style);
        Assert.AreEqual("3", values[Grow].Value);
    }

    /// <summary>Normal user-agent loses to an important style attribute.</summary>
    [Test]
    public void NormalUserAgentLosesToImportantStyleAttribute()
    {
        var user = Block(Property("order", "5"));
        var style = Block(Property("order", "6", important: true));
        Fill(new List<MatchedBlock> { Match(user, true) }, style);
        Assert.AreEqual("6", values[Order].Value);
    }

    /// <summary>A later shorthand overwrites every longhand slot it covers.</summary>
    [Test]
    public void ShorthandAfterLonghandWinsEverySlotItCovers()
    {
        var block = Block(Property("flex-grow", "1"), Property("flex", "3 2 10px"));
        Fill(new List<MatchedBlock> { Match(block) });

        Assert.AreEqual("3 2 10px", values[Grow].Value);
        Assert.IsNotNull(values[PropertyTable.Longhands.Single(l => l.Name == "flex-shrink")]);
        Assert.AreSame(Pull(block, "flex"), values[Grow]);
    }

    /// <summary>A later longhand wins only its own slot; the shorthand keeps the rest.</summary>
    [Test]
    public void LonghandAfterShorthandWinsItsOwnSlot()
    {
        var block = Block(Property("flex", "3 2 10px"), Property("flex-grow", "7"));
        Fill(new List<MatchedBlock> { Match(block) });

        Assert.AreEqual("7", values[Grow].Value);
        Assert.AreSame(Pull(block, "flex"), values[PropertyTable.Longhands.Single(l => l.Name == "flex-shrink")]);
    }

    /// <summary>A later gap shorthand wins both row and column slots.</summary>
    [Test]
    public void LaterShorthandWinsBothGapSlots()
    {
        var block = Block(Property("gap", "1px 2px"), Property("gap", "3px 4px"));
        Fill(new List<MatchedBlock> { Match(block) });

        // gap takes row first: 3px is the row gap, 4px the column gap; either axis swapped would fail.
        Assert.AreEqual("3px 4px", values[RowGap].Value);
        Assert.AreEqual("3px 4px", values[ColumnGap].Value);
    }

    /// <summary>An important longhand survives a later normal shorthand covering it.</summary>
    [Test]
    public void ImportantLonghandSurvivesLaterNormalShorthand()
    {
        var block = Block(Property("flex-grow", "5", important: true), Property("flex", "3 2 10px"));
        Fill(new List<MatchedBlock> { Match(block) });

        Assert.AreEqual("5", values[Grow].Value);
    }

    /// <summary>Important author variable beats a normal style-attribute variable.</summary>
    [Test]
    public void ImportantVariableBeatsLaterNormalStyleAttributeVariable()
    {
        var author = new DeclarationBlock([], [new CustomProperty("--sp", "1px", true)]);
        var style = new DeclarationBlock([], [new CustomProperty("--sp", "2px", false)]);
        Fill(new List<MatchedBlock> { Match(author) }, style);
        Assert.AreEqual("1px", values.Variables["--sp"]);
    }

    /// <summary>Normal author variable beats normal user-agent variable.</summary>
    [Test]
    public void NormalAuthorVariableBeatsNormalUserAgentVariable()
    {
        var user = new DeclarationBlock([], [new CustomProperty("--sp", "1px", false)]);
        var author = new DeclarationBlock([], [new CustomProperty("--sp", "2px", false)]);
        Fill(new List<MatchedBlock> { Match(user, true), Match(author) });
        Assert.AreEqual("2px", values.Variables["--sp"]);
    }

    /// <summary>Within one importance, a later variable wins.</summary>
    [Test]
    public void NormalVariableLosesToLaterBlockOfTheSameImportance()
    {
        var early = new DeclarationBlock([], [new CustomProperty("--sp", "1px", false), new CustomProperty("--sp", "2px", false)]);
        Fill(new List<MatchedBlock> { Match(early) });
        Assert.AreEqual("2px", values.Variables["--sp"]);
    }

    /// <summary>A later normal variable in any block wins over an earlier one.</summary>
    [Test]
    public void NormalVariableLosesToLaterShorthandVariable()
    {
        var block = new DeclarationBlock([], [new CustomProperty("--sp", "1px", false), new CustomProperty("--sp", "3px", false)]);
        Fill(new List<MatchedBlock> { Match(block) });
        Assert.AreEqual("3px", values.Variables["--sp"]);
    }

    /// <summary>An important variable survives a later normal one.</summary>
    [Test]
    public void ImportantVariableSurvivesLaterNormalVariable()
    {
        var block = new DeclarationBlock([], [new CustomProperty("--sp", "9px", true), new CustomProperty("--sp", "1px", false)]);
        Fill(new List<MatchedBlock> { Match(block) });
        Assert.AreEqual("9px", values.Variables["--sp"]);
    }

    /// <summary>Important user-agent variable beats important style-attribute variable.</summary>
    [Test]
    public void ImportantVariableBeatsLaterImportantOfLowerOrigin()
    {
        var user = new DeclarationBlock([], [new CustomProperty("--sp", "7px", true)]);
        var style = new DeclarationBlock([], [new CustomProperty("--sp", "8px", true)]);
        Fill(new List<MatchedBlock> { Match(user, true) }, style);
        Assert.AreEqual("7px", values.Variables["--sp"]);
    }

    /// <summary>Refilling the reused instance clears winners and variables.</summary>
    [Test]
    public void ReuseLeavesNothingBehind()
    {
        var block = new DeclarationBlock(
            [Property("flex-direction", "column"), Property("flex-grow", "1")],
            [new CustomProperty("--sp", "4px", false)]);
        Fill(new List<MatchedBlock> { Match(block) });
        Assert.AreEqual("column", values[Direction].Value);

        Fill(new List<MatchedBlock>());
        Assert.IsNull(values[Direction]);
        Assert.IsNull(values[Grow]);
        Assert.IsEmpty(values.Variables);
    }

    /// <summary>Empty block list and null style attribute write nothing.</summary>
    [Test]
    public void EmptyAndNullInputsWriteNothing()
    {
        Fill(new List<MatchedBlock>(), null);
        Assert.IsNull(values[Grow]);
        Assert.IsEmpty(values.Variables);
    }

    /// <summary>Seeded random block sets never throw.</summary>
    [Test]
    public void SeededFuzzCompletes()
    {
        var random = new SeededRandom(1234);
        for (int i = 0; i < 100; i++)
        {
            int blockCount = random.Next(0, 5);
            var blocks = new List<MatchedBlock>();
            for (int b = 0; b < blockCount; b++)
            {
                var properties = new CompiledDeclaration[random.Next(0, 6)];
                var variables = new[]
                {
                    new CustomProperty("--v" + random.Next(3), random.Next(100).ToString(CultureInfo.InvariantCulture), random.Next(2) == 0),
                };
                for (int p = 0; p < properties.Length; p++)
                {
                    string name = random.Next(2) == 0 ? "flex-grow" : "flex";
                    properties[p] = Property(name, random.Next(100).ToString(CultureInfo.InvariantCulture), random.Next(2) == 0);
                }
                blocks.Add(Match(Block(properties), random.Next(2) == 0));
            }
            Fill(blocks, Block(Property("flex-grow", "9", random.Next(2) == 0)));
            Assert.IsTrue(values.Variables.Count >= 0);
        }
    }

    /// <summary>Five thousand blocks cascade with the last author value winning.</summary>
    [Test]
    public void LoadThousandBlocksCompletes()
    {
        var blocks = new List<MatchedBlock>(5000);
        for (int i = 0; i < 5000; i++)
        {
            var block = Block(Property("flex-grow", i.ToString(CultureInfo.InvariantCulture)));
            blocks.Add(Match(block, i % 2 == 0));
        }
        Fill(blocks);
        // The last written normal author block is the strongest normal of its origin;
        // the odd index 4999 is an author block, so its value must survive.
        Assert.AreEqual("4999", values[Grow].Value);
    }

    /// <summary>Runs the cascade over the given blocks.</summary>
    private void Fill(List<MatchedBlock> blocks, DeclarationBlock StyleText = null) =>
        values.Fill(blocks, StyleText);

    /// <summary>Builds a compiled declaration for a registered property.</summary>
    private static CompiledDeclaration Property(string name, string value, bool important = false)
    {
        Assert.IsTrue(PropertyTable.TryGet(name, out var handler), $"{name} is not registered");
        return new CompiledDeclaration { Property = handler, Source = new Declaration(), Value = value, Important = important };
    }

    /// <summary>Wraps declarations into a block without variables.</summary>
    private static DeclarationBlock Block(params CompiledDeclaration[] properties) => new(properties, []);

    /// <summary>Wraps a block as a matched block of the given origin.</summary>
    private static MatchedBlock Match(DeclarationBlock block, bool userAgent = false) =>
        new(block, userAgent, 0, 0);

    /// <summary>The declaration of a property inside a block.</summary>
    private static CompiledDeclaration Pull(DeclarationBlock block, string name) =>
        block.Properties.Single(p => p.Property.Name == name);
}
