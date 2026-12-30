using System.Linq;
using HtmlUi.Dom;
using NUnit.Framework;

namespace HtmlUi.Tests.Dom;

/// <summary>Which option of a select is chosen, from HTML and after changes from C#.</summary>
internal sealed class SelectControlTests
{
    private const string Three = "<option value=a>A</option><option value=b>B</option><option value=c>C</option>";

    private static Element Select(string attributes, string options, out DiagnosticBag bag)
    {
        bag = new DiagnosticBag();
        return HtmlParser.Parse($"<body><select id=s {attributes}>{options}</select></body>", "t.html", bag).GetElementById("s");
    }

    private static Element Select(string options = Three, string attributes = "") => Select(attributes, options, out _);

    private static string Checked(Element select)
        => string.Join(",", SelectControl.OptionsOf(select).Where(o => (o.State & ElementState.Checked) != 0).Select(SelectControl.ValueOfOption));

    private static string Marked(Element select)
        => string.Join(",", SelectControl.OptionsOf(select).Where(o => o.HasAttribute("selected")).Select(SelectControl.ValueOfOption));

    [TestCase("", Three, "a", TestName = "The first option is the default")]
    [TestCase("", "<option value=a disabled>A</option><option value=b>B</option>", "b", TestName = "A disabled option is no default")]
    [TestCase("", "<option value=a>A</option><option value=b selected>B</option>", "b", TestName = "The selected attribute decides")]
    [TestCase("", "<option value=a selected>A</option><option value=b selected>B</option>", "b", TestName = "The last selected option counts")]
    [TestCase("value=c", Three, "c", TestName = "The value of the select names an option")]
    [TestCase("value=c", "<option value=c>C</option><option value=b selected>B</option>", "b", TestName = "selected beats value as in browsers")]
    [TestCase("", "<option>  Very \n high </option>", "Very high", TestName = "Without a value the text is the value")]
    [TestCase("", "<option value=x disabled>X</option>", null, TestName = "Nothing to choose")]
    [TestCase("", "", null, TestName = "No options")]
    public void TheChosenOptionOfAPage(string attributes, string options, string expected)
    {
        var select = Select(attributes, options, out var bag);
        Assert.AreEqual(expected, SelectControl.ValueOf(select));
        Assert.AreEqual(expected ?? "", Checked(select));
        Assert.IsEmpty(bag.Items);
    }

    [TestCase("multiple", "", "\"multiple\"")]
    [TestCase("size=4", "", "\"size\"")]
    [TestCase("", "<optgroup label=x><option>A</option></optgroup>", "<optgroup>")]
    public void WhatIsNotSupportedIsReported(string attributes, string options, string message)
    {
        Select(attributes, options, out var bag);
        Assert.AreEqual("HTML004", bag.Items.Single().Code);
        StringAssert.Contains(message, bag.Items.Single().Message);
    }

    [Test] public void SettingTheValueMovesTheMark()
    {
        var select = Select();
        select.SetAttribute("value", "c");
        Assert.AreEqual("c", Checked(select));
        Assert.AreEqual("c", Marked(select));
        select.SetAttribute("value", "a");
        Assert.AreEqual("a", Checked(select));
        Assert.AreEqual("a", Marked(select));
    }

    [Test] public void MarkingAnOptionMovesTheValue()
    {
        var select = Select();
        select.SetAttribute("value", "c");
        SelectControl.OptionsOf(select)[1].SetAttribute("selected", "");
        Assert.AreEqual("b", select.GetAttribute("value"));
        Assert.AreEqual("b", Marked(select));
        Assert.AreEqual("b", Checked(select));
    }

    [Test] public void AValueCanBeSetBeforeItsOptionExists()
    {
        var select = Select("");
        select.SetAttribute("value", "b");
        foreach (string value in new[] { "a", "b", "c" })
        {
            var option = select.OwnerDocument.CreateElement("option");
            option.TextContent = value;
            select.AppendChild(option);
        }
        Assert.AreEqual("b", SelectControl.ValueOf(select));
        Assert.AreEqual("b", Checked(select));
        Assert.AreEqual("b", select.GetAttribute("value"));
    }

    [Test] public void RemovingTheChosenOptionFallsBackToTheDefault()
    {
        var select = Select();
        select.SetAttribute("value", "c");
        SelectControl.OptionsOf(select)[2].Remove();
        Assert.AreEqual("a", SelectControl.ValueOf(select));
        Assert.AreEqual("a", select.GetAttribute("value"));
        Assert.AreEqual("a", Checked(select));
    }

    [Test] public void ANewListKeepsTheValueWhenItStillExists()
    {
        var select = Select();
        select.SetAttribute("value", "b");
        select.InnerHtml = "<option value=x>X</option><option value=b>B</option>";
        Assert.AreEqual("b", SelectControl.ValueOf(select));
        select.InnerHtml = "<option value=x>X</option><option value=y selected>Y</option>";
        Assert.AreEqual("y", select.GetAttribute("value"));
        select.InnerHtml = "<option value=p>P</option>";
        Assert.AreEqual("p", select.GetAttribute("value"));
        Assert.AreEqual("p", Checked(select));
    }

    [Test] public void OfTwoOptionsWithOneValueTheChosenOneStays()
    {
        var select = Select("<option value=a>One</option><option value=a>Two</option>");
        var second = SelectControl.OptionsOf(select)[1];
        Assert.IsTrue(SelectControl.Choose(select, second));
        Assert.AreSame(second, SelectControl.ChosenOf(select));
        Assert.IsFalse(SelectControl.Choose(select, second), "It was chosen already.");
    }

    [Test] public void AnUnchangedValueLeavesThePageClean()
    {
        var select = Select();
        select.SetAttribute("value", "b");
        select.OwnerDocument.ClearDirty();
        select.SetAttribute("value", "b");
        Assert.AreEqual(DirtyKind.None, select.OwnerDocument.Dirty);
    }

    [Test] public void ACloneKeepsTheChoice()
    {
        var select = Select();
        select.SetAttribute("value", "b");
        Assert.AreEqual("b", Checked((Element)select.CloneNode(true)));
    }
}
