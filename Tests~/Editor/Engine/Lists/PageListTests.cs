using System;
using System.Collections.Generic;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine.Lists;

/// <summary>Rows keep their elements for as long as their items stay.</summary>
internal sealed class PageListTests
{
    private static readonly int[] ExpectedOnlyRowsOutOfOrderMove = new[] { 1, 2, 3, 4 };
    private static readonly int[] ExpectedOnlyRowsOutOfOrderMove2 = new[] { 0, 1, 2 };
    private static readonly string[] ExpectedAnObjectThatWasChangedInPlaceIsShown = new[] { "a", "old" };
    private static readonly string[] ExpectedAnObjectThatWasChangedInPlaceIsShown2 = new[] { "b", "two" };
    private static readonly int[] ExpectedUnchangedItemsCanBeSkipped = new[] { 2 };
    private static readonly string[] ExpectedClicksCarryThePresentItem = new[] { "new" };
    [Test] public void RowsAreAddedRemovedMovedAndRefilled()
    {
        var test = new ListPage();
        var list = test.Add();
        list.Update(ListPage.Players(1, 2, 3, 4));
        Assert.AreEqual("p1 p2 p3 p4", test.Names);
        Assert.AreEqual("p1p2p3p4", test.Container.TextContent, "What was there before is gone.");
        var (one, three) = (list.RowOf(1), list.RowOf(3));

        list.Update([new Player(3, "new"), new Player(5, "p5"), new Player(1, "p1")]);
        Assert.AreEqual("new p5 p1", test.Names);
        Assert.AreSame(one, list.RowOf(1));
        Assert.AreSame(three, list.RowOf(3));
        Assert.IsNull(list.RowOf(2));
        Assert.AreEqual(3, list.Count);

        list.Update([]);
        Assert.IsEmpty(test.Container.Children);
    }

    [Test] public void RandomChangesGiveTheRightOrder([Range(1, 5)] int seed)
    {
        var random = new SeededRandom(seed);
        var test = new ListPage();
        var list = test.Add();
        var known = new Dictionary<int, Element>();
        for (int step = 0; step < 60; step++)
        {
            int[] ids = [.. Enumerable.Range(0, 15).Where(_ => random.Next(3) > 0).OrderBy(_ => random.Next(3) == 0 ? random.Next(15) : 7)];
            list.Update(ListPage.Players(ids));
            Assert.AreEqual(string.Join(" ", ids.Select(static i => "p" + i)), test.Names);
            foreach (int id in ids)
                if (known.TryGetValue(id, out var row)) Assert.AreSame(row, list.RowOf(id));
            known = ids.ToDictionary(static i => i, i => list.RowOf(i));
        }
    }

    [Test] public void OnlyRowsOutOfOrderMove()
    {
        Assert.AreEqual(ExpectedOnlyRowsOutOfOrderMove, ChildOrder.LongestRise([1, 2, 3, 4, 0]));
        Assert.AreEqual(ExpectedOnlyRowsOutOfOrderMove2, ChildOrder.LongestRise([4, 0, 1, 2]));
        Assert.IsEmpty(ChildOrder.LongestRise([]));
    }

    [Test] public void AnEqualUpdateDrawsNothing()
    {
        var test = new ListPage();
        var list = test.Add();
        list.Update(ListPage.Players(1, 2, 3));
        test.Update();
        list.Update(ListPage.Players(1, 2, 3));
        Assert.AreEqual(DirtyKind.None, test.Page.Document.Dirty);
        Assert.IsFalse(test.Update());
    }

    [Test] public void AnObjectThatWasChangedInPlaceIsShown()
    {
        var test = new ListPage();
        var items = new List<string[]> { ExpectedAnObjectThatWasChangedInPlaceIsShown, ExpectedAnObjectThatWasChangedInPlaceIsShown2 };
        var list = test.Page.AddList("row", test.Container, (string[] i) => i[0], static (row, i) => row.QuerySelector(".name").TextContent = i[1]);
        list.Update(items);
        test.Update();
        items[0][1] = "new";
        list.Update(items);
        Assert.IsTrue(test.Update());
        Assert.AreEqual("new two", test.Names);
    }

    [Test] public void UnchangedItemsCanBeSkipped()
    {
        var test = new ListPage();
        var list = test.Add();
        list.IsUnchanged = static (before, now) => before == now;
        list.Update(ListPage.Players(1, 2, 3));
        test.Filled.Clear();
        list.Update([new Player(3, "p3"), new Player(2, "xx"), new Player(1, "p1")]);
        Assert.AreEqual(ExpectedUnchangedItemsCanBeSkipped, test.Filled);
        Assert.AreEqual("p3 xx p1", test.Names);
    }

    [Test] public void FocusAndScrollStayWithTheItem()
    {
        var test = new ListPage();
        var list = test.Add();
        list.Update(ListPage.Many(40));
        test.Update();
        Assert.IsTrue(list.Focus(15));
        test.Update();
        float scroll = test.Box.ScrollY;
        Assert.Greater(scroll, 0f);
        var focused = test.Page.FocusedElement;
        var changes = new List<Element>();
        test.Page.FocusChanged += (_, args) => changes.Add(args.Element);

        var items = ListPage.Many(40);
        items.Reverse();
        items.RemoveAt(3);
        list.Update(items);
        test.Update();
        Assert.AreSame(focused, test.Page.FocusedElement);
        Assert.IsTrue(focused.State.HasFlag(ElementState.FocusVisible));
        Assert.AreEqual(scroll, test.Box.ScrollY);
        Assert.IsEmpty(changes);
    }

    [Test] public void TextBeingEditedSurvivesAnUpdate()
    {
        var test = new ListPage(ListPage.FieldRow);
        var list = test.Add();
        list.Update(ListPage.Players(1, 2, 3));
        test.Update();
        list.Focus(2);
        test.Page.TypeText("abcd");
        test.Page.PressEditKey(EditKey.Left);
        list.Update([new Player(3, "c"), new Player(2, "from the game"), new Player(1, "a")]);
        test.Update();
        test.Page.TypeText("X");
        Assert.AreEqual("abcXd", test.Page.EditedField.GetAttribute("value"));
        Assert.AreEqual("c", list.RowOf(3).QuerySelector("input").GetAttribute("value"));

        test.Page.Blur();
        list.Update(ListPage.Players(2));
        Assert.AreEqual("p2", list.RowOf(2).QuerySelector("input").GetAttribute("value"));
    }

    /// <summary>The next item that stayed, else the previous one; locked rows cannot have the focus.</summary>
    [TestCase(new[] { 1, 2, 4, 5 }, 4)]
    [TestCase(new[] { 5, 2, 1 }, 5)]
    [TestCase(new[] { 1, 2 }, 2)]
    [TestCase(new[] { 8, 9 }, 9)]
    [TestCase(new int[0], -1)]
    public void ARemovedItemHandsItsFocusOver(int[] left, int expected)
    {
        var test = new ListPage();
        var list = test.Add();
        list.Update(ListPage.Players(1, 2, 3, 4, 5));
        test.Update();
        list.Focus(3);
        test.Update();
        var changes = new List<Element>();
        test.Page.FocusChanged += (_, args) => changes.Add(args.Element);
        list.Update(ListPage.Players(left));
        test.Update();
        Assert.AreEqual(expected, ListPage.FocusedId(list, test.Page));
        Assert.AreEqual(1, changes.Count, "The focus goes over directly.");
    }

    [Test] public void DownGoesThroughTheWholeListBeforeItLeaves()
    {
        var test = new ListPage();
        var list = test.Add();
        list.Update(ListPage.Many(30));
        test.Update();
        list.Focus(0);
        for (int i = 1; i < 30; i++)
        {
            test.Page.Navigate(NavDirection.Down);
            Assert.AreEqual(i, ListPage.FocusedId(list, test.Page));
        }
        test.Page.Navigate(NavDirection.Down);
        Assert.AreEqual("after", test.Page.FocusedElement.Id);
    }

    [Test] public void LockedRowsDoNotInheritTheFocus()
    {
        var test = new ListPage();
        var list = test.Add();
        list.Update(ListPage.Players(1, 2, 3, 4));
        test.Update();
        list.Focus(2);
        list.Update([new Player(1, "a"), new Player(3, "c", IsLocked: true), new Player(4, "d")]);
        test.Update();
        Assert.AreEqual(4, ListPage.FocusedId(list, test.Page));
    }

    [Test] public void TheFocusGoesToTheSameControlOfTheOtherRow()
    {
        var test = new ListPage("<div class=row><button class=a>a</button><button class=b>b</button></div>");
        var list = test.Add();
        list.Update(ListPage.Players(1, 2));
        test.Update();
        test.Page.Focus(list.RowOf(1).QuerySelector(".b"));
        list.Update(ListPage.Players(2));
        Assert.AreSame(list.RowOf(2).QuerySelector(".b"), test.Page.FocusedElement);
    }

    [Test] public void RepeatedKeysAreReportedOnceAndStillShown()
    {
        var test = new ListPage();
        var list = test.Add();
        for (int i = 0; i < 2; i++)
        {
            list.Update([new Player(7, "a"), new Player(7, "b"), new Player(7, "c"), new Player(8, "d")]);
            Assert.AreEqual("a b c d", test.Names);
        }
        var message = test.Page.Diagnostics.Items.Single(static d => d.Code == "LIST001");
        StringAssert.Contains("#list", message.Message);
        StringAssert.Contains("'7'", message.Message);
        Assert.AreEqual("a", list.RowOf(7).TextContent);
    }

    [Test] public void ClicksCarryThePresentItem()
    {
        var test = new ListPage();
        var list = test.Add();
        var bought = new List<string>();
        list.OnClick(".buy", player => bought.Add(player.Name));
        list.Update([new Player(1, "old")]);
        list.Update([new Player(1, "new"), new Player(2, "x", IsLocked: true)]);
        test.Update();
        test.Page.PointerMove(5, 25);
        test.Page.PointerDown(0);
        test.Page.PointerUp(0);
        Assert.AreEqual(ExpectedClicksCarryThePresentItem, bought);
        Assert.IsFalse(list.TryGetItem(test.Container, out _));
        Assert.Throws<ArgumentException>(() => list.OnClick("..", static _ => { }));
    }

    [Test] public void MistakesInCodeAreNamed()
    {
        var (test, other) = (new ListPage(), new ListPage());
        Assert.Throws<InvalidOperationException>(() => test.Page.AddList("row", other.Container, static (int i) => i, static (_, _) => { }));
        Assert.Throws<InvalidOperationException>(() => test.Page.AddList("list", test.Container, static (int i) => i, static (_, _) => { }));
        Assert.Throws<ArgumentOutOfRangeException>(() => test.AddVirtual(0f));
        PageList<int, int> list = null;
        list = test.Page.AddList("row", test.Container, static (int i) => i, (_, _) => list.Update([]));
        Assert.DoesNotThrow(() => list.Update([1]));
        Assert.AreEqual(1, test.Page.Diagnostics.Items.Count(d => d.Code == "HTML011"));
        StringAssert.Contains("already has a list", Assert.Throws<InvalidOperationException>(() => test.Add()).Message);
    }

    [Test] public void AFillThatFailsIsRepeated()
    {
        var test = new ListPage();
        bool fails = false;
        var list = test.Page.AddVirtualList("row", test.Container, 20, static (Player p) => p.Id, (row, p) =>
        {
            if (fails && p.Id == 2) throw new FormatException();
            row.QuerySelector(".name").TextContent = p.Name;
        });
        list.Update(ListPage.Players(1, 2, 3));
        test.Update();
        fails = true;
        Assert.DoesNotThrow(() => list.Update([new Player(1, "a"), new Player(2, "b"), new Player(3, "c")]));
        Assert.AreEqual(1, test.Page.Diagnostics.Items.Count(d => d.Code == "HTML011"));
        fails = false;
        test.Update();
        Assert.AreEqual("a b c", test.Names);
    }
}
