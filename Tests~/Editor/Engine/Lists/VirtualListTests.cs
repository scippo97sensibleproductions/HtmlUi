using System;
using System.Collections.Generic;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine.Lists;

/// <summary>A virtual list looks and reacts like a complete one, with few rows.</summary>
internal sealed class VirtualListTests
{
    /// <summary>10 visible rows, 4 spare ones on both sides, both ends, the focus and its neighbours.</summary>
    private const int MaxRows = 24;

    private static (ListPage Test, PageList<Player, int> List, List<Player> Items) Open(int count = 10_000, string row = ListPage.ButtonRow, string css = "")
    {
        var test = new ListPage(row, css);
        var list = test.AddVirtual();
        var items = ListPage.Many(count);
        list.Update(items);
        test.Update();
        return (test, list, items);
    }

    private static void Check(ListPage test, PageList<Player, int> list, List<Player> items)
    {
        Assert.AreEqual("", test.MissingRows(list, items));
        Assert.LessOrEqual(test.Rows.Count, MaxRows);
        Assert.IsEmpty(test.Page.Diagnostics.Items.Select(static d => d.ToString()));
    }

    [Test] public void TenThousandItemsBuildFewRows()
    {
        var (test, list, items) = Open();
        Check(test, list, items);
        Assert.AreEqual(200_000f, test.Box.ScrollHeight);
        Assert.LessOrEqual(test.Filled.Count, 2 * MaxRows, "Rows out of view are not even made.");
        Assert.IsFalse(test.Update(), "Nothing changed.");
    }

    [Test] public void TheWheelScrolls()
    {
        var (test, list, items) = Open();
        test.Page.PointerMove(50, 100);
        foreach (int step in new[] { 7, 7, 13, 200, 1999, 60_000, -500, 1_000_000, -33, -1_000_000 })
        {
            test.Page.Wheel(0, step);
            test.Page.Wheel(0, 1);
            Assert.IsTrue(test.Update());
            Check(test, list, items);
            Assert.IsFalse(test.Update());
        }
    }

    [Test] public void TheScrollbarScrolls()
    {
        var (test, list, items) = Open();
        test.Page.PointerMove(298, 25);
        test.Page.PointerDown(0);
        foreach (int y in new[] { 100, 101, 60, 219, 20 })
        {
            test.Page.PointerMove(298, y);
            test.Update();
            Check(test, list, items);
        }
        test.Page.PointerMove(298, 219);
        test.Page.PointerUp(0);
        test.Update();
        Assert.AreEqual(199_800f, test.Box.ScrollY);
        Check(test, list, items);
    }

    /// <summary>With and without a frame between two presses.</summary>
    [Test] public void DirectionsMoveThroughAllRows([Values] bool updates)
    {
        var (test, list, items) = Open(200);
        test.Page.Focus(test.Page.Get("before"));
        for (int i = 0; i < 200; i++)
        {
            Assert.IsTrue(test.Page.Navigate(NavDirection.Down));
            if (updates) test.Update();
            Assert.AreEqual(i, ListPage.FocusedId(list, test.Page));
        }
        test.Update();
        Check(test, list, items);
        test.Page.Navigate(NavDirection.Down);
        Assert.AreEqual("after", test.Page.FocusedElement.Id);
        for (int i = 199; i >= 0; i--)
        {
            test.Page.Navigate(NavDirection.Up);
            if (updates) test.Update();
            Assert.AreEqual(i, ListPage.FocusedId(list, test.Page));
        }
        test.Page.Navigate(NavDirection.Up);
        Assert.AreEqual("before", test.Page.FocusedElement.Id);
    }

    [Test] public void TabMovesThroughAllRowsBothWays([Values] bool backwards)
    {
        var (test, list, _) = Open(100);
        test.Page.Focus(test.Page.Get(backwards ? "after" : "before"));
        for (int i = 0; i < 100; i++)
        {
            test.Page.MoveFocus(backwards);
            test.Update();
            Assert.AreEqual(backwards ? 99 - i : i, ListPage.FocusedId(list, test.Page));
        }
        test.Page.MoveFocus(backwards);
        Assert.AreEqual(backwards ? "before" : "after", test.Page.FocusedElement.Id);
    }

    [Test] public void DirectionsJumpOverManyLockedRows()
    {
        var (test, list, items) = Open(300);
        for (int i = 3; i < 250; i++) items[i] = items[i] with { IsLocked = true };
        list.Update(items);
        test.Update();
        list.Focus(2);
        test.Update();
        Assert.IsTrue(test.Page.Navigate(NavDirection.Down));
        Assert.AreEqual(250, ListPage.FocusedId(list, test.Page));
        test.Update();
        Check(test, list, items);
        test.Page.Navigate(NavDirection.Up);
        Assert.AreEqual(2, ListPage.FocusedId(list, test.Page));
    }

    [Test] public void TheFocusStaysWhenItsRowIsScrolledAway()
    {
        var (test, list, items) = Open(row: ListPage.FieldRow);
        list.Focus(5);
        test.Page.TypeText("typed");
        test.Update();
        test.Page.PointerMove(50, 100);
        test.Page.Wheel(0, 50_000);
        test.Update();
        Check(test, list, items);
        test.Page.TypeText("!");
        test.Update();
        Assert.AreEqual("typed!", test.Page.EditedField.GetAttribute("value"));
        Assert.AreEqual(50_000f, test.Box.ScrollY);

        test.Page.Navigate(NavDirection.Down);
        test.Update();
        Assert.AreEqual(6, ListPage.FocusedId(list, test.Page));
        Check(test, list, items);
    }

    [Test] public void ScrollToAndFocusReachEveryItem()
    {
        var (test, list, items) = Open();
        Assert.IsNull(list.RowOf(7000));
        Assert.IsTrue(list.ScrollTo(7000));
        test.Update();
        Check(test, list, items);
        Assert.AreEqual(7001 * 20f - 200f, test.Box.ScrollY);
        Assert.IsTrue(list.Focus(9000));
        test.Update();
        Assert.AreEqual(9000, ListPage.FocusedId(list, test.Page));
        Check(test, list, items);
        Assert.IsFalse(list.ScrollTo(10_000));
    }

    [Test] public void UpdatesKeepScrollAndFocusAndShowNewContent()
    {
        var (test, list, items) = Open();
        list.Focus(500);
        test.Update();
        var (scroll, focused) = (test.Box.ScrollY, test.Page.FocusedElement);
        // As many items as before, and all but one the same.
        items[499] = items[499] with { Name = "changed" };
        list.Update(items);
        Assert.IsTrue(test.Update());
        Assert.AreEqual("changed", list.RowOf(499).TextContent);
        items.Insert(0, new Player(-1, "first"));
        list.Update(items);
        test.Update();
        Assert.AreEqual(scroll, test.Box.ScrollY);
        Assert.AreSame(focused, test.Page.FocusedElement);
        Check(test, list, items);
    }

    [Test] public void AShorterListScrollsBack()
    {
        var (test, list, items) = Open();
        list.ScrollTo(9999);
        test.Update();
        foreach (int count in new[] { 300, 4, 0, 300 })
        {
            items = ListPage.Many(count);
            list.Update(items);
            test.Update();
            Check(test, list, items);
        }
    }

    [Test] public void ARemovedFocusGoesToARowThatWasNotBuilt()
    {
        var (test, list, items) = Open();
        list.Focus(100);
        test.Update();
        list.Update(items = [.. items.Where(static p => p.Id is < 100 or >= 400)]);
        test.Update();
        Assert.AreEqual(400, ListPage.FocusedId(list, test.Page));
        Check(test, list, items);
    }

    [Test] public void ARemovedFocusOutOfViewDoesNotScroll()
    {
        var (test, list, items) = Open();
        list.Focus(5);
        test.Page.PointerMove(50, 100);
        test.Page.Wheel(0, 50_000);
        test.Update();
        items.RemoveAt(5);
        list.Update(items);
        test.Update();
        Assert.AreEqual(50_000f, test.Box.ScrollY);
        Assert.AreEqual(6, ListPage.FocusedId(list, test.Page));
        Check(test, list, items);
    }

    [Test] public void AHiddenListFillsUpWhenItIsShown()
    {
        var test = new ListPage(css: ".gone { display: none }");
        test.Container.ClassList.Add("gone");
        test.Update();
        var list = test.AddVirtual();
        var items = ListPage.Many(1000);
        list.Update(items);
        test.Update();
        test.Container.ClassList.Remove("gone");
        test.Update();
        Check(test, list, items);
    }

    [Test] public void AHigherListShowsMoreRows()
    {
        var (test, list, items) = Open(css: "#list.high { height: 260px }");
        list.ScrollTo(5000);
        test.Update();
        test.Container.ClassList.Add("high");
        test.Update();
        Assert.AreEqual("", test.MissingRows(list, items));
    }

    /// <summary>Space between rows, whichever way the page makes it.</summary>
    [TestCase("#list { display: flex; flex-direction: column; gap: 5px } .row { height: 15px; flex: none }")]
    [TestCase(".row { height: 15px; margin-bottom: 5px }")]
    [TestCase("#list { padding: 0 7px } .row { height: 18px; border-top: 2px solid red }")]
    [TestCase("#list > * { padding: 3px; margin: 9px; border: 1px solid red } #list > .row { padding: 0; margin: 0; border: 0 }")]
    public void SpaceBetweenRowsIsPartOfTheRowHeight(string css)
    {
        var (test, list, items) = Open(css: css);
        test.Page.PointerMove(50, 100);
        foreach (int step in new[] { 333, 20, 20, 20, 20, 5000 })
        {
            test.Page.Wheel(0, step);
            test.Update();
            for (int i = (int)(test.Box.ScrollY / 20) + 1; i < (test.Box.ScrollY + 180) / 20; i++)
                Assert.AreEqual(i * 20f, list.RowOf(items[i].Id).GetBox().Y - list.RowOf(0).GetBox().Y, 0.1f);
            Assert.IsEmpty(test.Page.Diagnostics.Items.Select(static d => d.ToString()));
        }
    }

    [TestCase(".row { height: 26px }", "LIST002")]
    [TestCase(".row { display: inline-block }", "LIST002")]
    [TestCase(".row { margin: 5px 0; height: 15px }", "LIST002")]
    [TestCase("#list { overflow: visible }", "LIST003")]
    [TestCase("#list { height: auto }", "LIST003")]
    public void PagesThatCannotWorkAreReportedOnce(string css, string code)
    {
        var (test, list, _) = Open(css: css);
        list.ScrollTo(5000);
        test.Update();
        test.Update();
        Assert.AreEqual(1, test.Page.Diagnostics.Items.Count(d => d.Code == code), string.Join("\n", test.Page.Diagnostics.Items));
        Assert.Less(test.Rows.Count, 200);
    }

    [Test] public void AListThatIsTooHighIsReported()
    {
        var (test, _, _) = Open(500_001);
        Assert.AreEqual(1, test.Page.Diagnostics.Items.Count(static d => d.Code == "LIST004"));
    }

    [Test] public void ARestingListCostsNoMemory()
    {
        var (test, list, _) = Open();
        list.Focus(50);
        for (int i = 0; i < 5; i++) test.Update();
        var rows = (IPageRows)list;
        rows.Follow(isLaidOut: true);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++) rows.Follow(isLaidOut: true);
        Assert.Less(GC.GetAllocatedBytesForCurrentThread() - before, 100, "Less than a byte per frame, so none; the runtime itself may need a few once.");
    }
}
