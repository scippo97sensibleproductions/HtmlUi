using System.Linq;
using HtmlUi.Css;
using HtmlUi.Dom;
using NUnit.Framework;

namespace HtmlUi.Tests.Css.Properties;

internal sealed class GridPropertiesTests
{
    private static GridTrackSize Px(float px) => GridTrackSize.Of(Length.FromPx(px));

    /// <summary>Every way to write one track.</summary>
    [Test] public void TracksOfEveryKind()
    {
        var columns = PropertyCases.Apply("grid-template-columns", "100px 1em 25% 1.5fr auto min-content max-content calc(10% + 5px)").GridTemplateColumns;
        GridTrackSize[] expected =
        [
            Px(100f), Px(20f), GridTrackSize.Of(Length.FromPercent(25f)), GridTrackSize.Fraction(1.5f), GridTrackSize.Auto,
            GridTrackSize.Of(new Length(LengthKind.MinContent, 0f, 0f)), GridTrackSize.Of(new Length(LengthKind.MaxContent, 0f, 0f)),
            GridTrackSize.Of(new Length(LengthKind.Value, 5f, 10f)),
        ];
        Assert.AreEqual(expected, columns.Leading.ToArray());
        Assert.AreEqual(GridRepeat.None, columns.Repeat);
    }

    [Test] public void MinmaxKeepsBothSizes()
    {
        var rows = PropertyCases.Apply("grid-template-rows", "minmax(10px, 2fr) MINMAX(auto,50%)").GridTemplateRows.Leading;
        Assert.AreEqual((Length.FromPx(10f), 2f), (rows[0].Min, rows[0].Flex));
        Assert.AreEqual(new GridTrackSize(Length.Auto, Length.FromPercent(50f)), rows[1]);
    }

    [Test] public void RepeatWithANumberIsWrittenOut()
        => Assert.AreEqual(new[] { Px(5f), Px(1f), Px(2f), Px(1f), Px(2f), Px(6f) },
            PropertyCases.Apply("grid-template-columns", "5px repeat(2, 1px 2px) 6px").GridTemplateColumns.Leading.ToArray());

    [TestCase("auto-fill", GridRepeat.Fill)]
    [TestCase("auto-fit", GridRepeat.Fit)]
    public void AutomaticRepeatIsLeftToLayout(string keyword, GridRepeat kind)
    {
        var columns = PropertyCases.Apply("grid-template-columns", $"5px repeat({keyword}, minmax(90px, 1fr)) 6px").GridTemplateColumns;
        Assert.AreEqual((kind, 1, 1, 1), (columns.Repeat, columns.Leading.Length, columns.Repeated.Length, columns.Trailing.Length));
    }

    [TestCase("auto", GridLineKind.Auto, 0)]
    [TestCase("3", GridLineKind.Line, 3)]
    [TestCase("-1", GridLineKind.Line, -1)]
    [TestCase("span 2", GridLineKind.Span, 2)]
    [TestCase("2 span", GridLineKind.Span, 2)]
    public void Lines(string value, GridLineKind kind, int number)
        => Assert.AreEqual(new GridLine(kind, number), PropertyCases.Apply("grid-row-start", value).GridRowStart);

    [Test] public void ColumnAndRowTakeOneOrTwoLines()
    {
        var style = PropertyCases.Apply("grid-column", "2 / span 3");
        Assert.AreEqual((GridLine.At(2), GridLine.Span(3)), (style.GridColumnStart, style.GridColumnEnd));
        style = PropertyCases.Apply("grid-row", "span 2");
        Assert.AreEqual((GridLine.Span(2), GridLine.Auto), (style.GridRowStart, style.GridRowEnd));
    }

    [TestCase("row", GridAutoFlow.Row)]
    [TestCase("dense", GridAutoFlow.RowDense)]
    [TestCase("dense column", GridAutoFlow.ColumnDense)]
    [TestCase("column", GridAutoFlow.Column)]
    public void Flow(string value, GridAutoFlow flow) => Assert.AreEqual(flow, PropertyCases.Apply("grid-auto-flow", value).GridAutoFlow);

    [Test] public void PlaceShorthandsGiveTheVerticalAxisFirst()
    {
        var style = PropertyCases.Apply("place-items", "end center");
        Assert.AreEqual((Align.End, Align.Center), (style.AlignItems, style.JustifyItems));
        style = PropertyCases.Apply("place-self", "center");
        Assert.AreEqual((Align.Center, Align.Center), (style.AlignSelf, style.JustifySelf));
    }

    [TestCase("grid-template-columns", "")]
    [TestCase("grid-template-columns", "[start] 100px")]
    [TestCase("grid-template-columns", "subgrid")]
    [TestCase("grid-template-rows", "masonry")]
    [TestCase("grid-template-columns", "-5px")]
    [TestCase("grid-template-columns", "-1fr")]
    [TestCase("grid-template-columns", "100")]
    [TestCase("grid-template-columns", "none 100px")]
    [TestCase("grid-template-columns", "fit-content(100px)")]
    [TestCase("grid-template-columns", "minmax(1fr, 100px)")]
    [TestCase("grid-template-columns", "minmax(100px)")]
    [TestCase("grid-template-columns", "repeat(0, 1px)")]
    [TestCase("grid-template-columns", "repeat(100000000, 1px)")]
    [TestCase("grid-template-columns", "repeat(2, repeat(2, 1px))")]
    [TestCase("grid-template-columns", "repeat(auto-fill, 1fr)")]
    [TestCase("grid-template-columns", "repeat(auto-fill, 10px) auto")]
    [TestCase("grid-template-columns", "repeat(auto-fill, 10px) repeat(auto-fit, 10px)")]
    [TestCase("grid-auto-rows", "none")]
    [TestCase("grid-auto-rows", "repeat(2, 1px)")]
    [TestCase("grid-column", "0")]
    [TestCase("grid-column", "span 0")]
    [TestCase("grid-column", "name")]
    [TestCase("grid-column", "1 / 2 / 3")]
    [TestCase("grid-column", "1 /")]
    [TestCase("grid-auto-flow", "row column")]
    [TestCase("justify-items", "auto")]
    [TestCase("justify-self", "space-between")]
    public void Refused(string name, string value) => Assert.IsFalse(PropertyCases.Accepts(name, value));

    /// <summary>The cascade compares styles to find out what to do again, so equal lists have to be equal.</summary>
    [TestCase("grid-template-columns", "10px repeat(auto-fill, 20px)", "10px repeat(auto-fit, 20px)")]
    [TestCase("grid-template-rows", "10px 20px", "10px 21px")]
    [TestCase("grid-auto-rows", "10px 20px", "10px 21px")]
    public void EqualityLooksAtTheTracks(string name, string value, string other)
    {
        var handler = PropertyTable.Longhands.Single(l => l.Name == name);
        Assert.IsTrue(handler.AreEqual(PropertyCases.Apply(name, value), PropertyCases.Apply(name, value)));
        Assert.IsFalse(handler.AreEqual(PropertyCases.Apply(name, value), PropertyCases.Apply(name, other)));
    }

    /// <summary>Nothing of a grid that is missing goes by without a message.</summary>
    [TestCase("grid-template-areas: 'a b'", "CSS010", "grid-column")]
    [TestCase("grid-area: 1 / 2", "CSS010", "grid-row")]
    [TestCase("grid: auto / 1fr", "CSS010", "grid-template-columns")]
    [TestCase("grid-gap: 4px", "CSS010", "use gap")]
    [TestCase("grid-template-columns: [a] 1fr", "CSS011", "repeat(")]
    [TestCase("grid-template-columns: subgrid", "CSS011", "repeat(")]
    public void ReportedWithAWayOut(string declaration, string code, string hint)
    {
        var diagnostics = new DiagnosticBag();
        var engine = new StyleEngine(diagnostics);
        engine.AddStylesheet(CssParser.Parse($"p {{ {declaration} }}", "t.css", 1, diagnostics));
        engine.Update(HtmlParser.Parse("<p>x</p>", "t.html", diagnostics), 0);
        var message = diagnostics.Items.Single();
        Assert.AreEqual(code, message.Code);
        StringAssert.Contains(hint, message.ToString());
    }
}
