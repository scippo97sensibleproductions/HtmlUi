using System.Collections.Generic;
using System.Linq;
using HtmlUi.Cli;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Layout;
using HtmlUi.Tests.Engine;
using NUnit.Framework;

namespace HtmlUi.Tests.Cli;

/// <summary>The htmlui preview states: showing, classing, opening and checking without editing the page.</summary>
internal sealed class CliStatesTests
{
    private static readonly string[] ExpectedCheckFiresEventsAndFollowsTheRadioGroup = new[] { "change agree", "change tab-other" };
    private static readonly string[] ExpectedRepeatedFlagsCollectInOrder = new[] { "a", "b", "c" };
    private static readonly string[] ExpectedRepeatedFlagsCollectInOrder2 = new[] { "d" };
    private static readonly string[] ExpectedRepeatedFlagsCollectInOrder3 = new[] { "e", "f" };
    /// <summary>Loads a page from memory, like the engine tests do.</summary>
    private static UiPage Open(string body, string styles = "")
    {
        var loader = new MemoryLoader().Add("t.html",
            $"<!doctype html><html><head><title>t</title><meta name=viewport content='width=1000,height=600'><style>{styles}</style></head><body>{body}</body></html>");
        var page = UiPage.Load("t.html", loader, new NoImages());
        page.SetViewport(1000, 600);
        return page;
    }

    /// <summary>Reads the element by id.</summary>
    private static Element Get(UiPage page, string id) => page.Document.GetElementById(id);

    /// <summary>Parses a command line the way the tool does, or fails the test.</summary>
    private static CommandLine Parse(params string[] args)
    {
        Assert.IsTrue(CommandLine.TryParse(args, out var line), string.Join(' ', args));
        return line;
    }

    [Test] public void ShowRemovesHiddenAndTheElementTakesSpaceAfterUpdate()
    {
        var page = Open("<div id=goal hidden>Goal</div><div id=after>After</div>");
        page.Update(0);
        Assert.IsNull(Get(page, "goal").GetBox(), "Hidden before the state is applied.");
        var line = Parse("render", "t.html", "-o", "out.png", "--show", "goal");
        Assert.IsTrue(line.States.Apply(page.Document, out string error), error);
        page.Update(0);
        Assert.IsFalse(Get(page, "goal").HasAttribute("hidden"));
        Assert.IsNotNull(Get(page, "goal").GetBox(), "The shown element is laid out.");
        Assert.Greater(Get(page, "after").GetBox().Y, Get(page, "goal").GetBox().Y);
    }

    [Test] public void ClassByIdAndByTag()
    {
        var page = Open("<div id=a>A</div><p>B</p><p>C</p>", "body.lesson p { color: red }");
        var line = Parse("check", "t.html", "--class", "a:big", "--class", "body:lesson");
        Assert.IsTrue(line.States.Apply(page.Document, out string error), error);
        Assert.IsTrue(Get(page, "a").ClassList.Contains("big"));
        Assert.IsTrue(page.Document.Body.ClassList.Contains("lesson"));
        Assert.IsFalse(page.Document.Elements.Where(e => e.TagName == "p").Any(e => e.ClassList.Contains("lesson")));
    }

    [Test] public void OpenMakesTheDialogModalAfterUpdate()
    {
        var page = Open("<button id=behind>Behind</button><dialog id=quit-dialog><button id=yes>Yes</button></dialog>"
            + "<input id=tab-a type=radio name=tabs checked><input id=tab-b type=radio name=tabs>");
        var line = Parse("render", "t.html", "-o", "out.png", "--open", "quit-dialog");
        Assert.IsTrue(line.States.Apply(page.Document, out string error), error);
        Assert.IsTrue(Get(page, "quit-dialog").HasAttribute("open"));
        page.Update(0);
        Assert.AreEqual("quit-dialog", page.ModalRoot?.Id, "The open dialog keeps the input to itself.");
        Assert.IsFalse(page.Focus(Get(page, "behind")), "Controls outside the dialog cannot be focused.");
    }

    [Test] public void CheckFiresEventsAndFollowsTheRadioGroup()
    {
        var page = Open("<input id=agree type=checkbox>"
            + "<input id=tab-rules type=radio name=tabs checked><input id=tab-other type=radio name=tabs>");
        var heard = new List<string>();
        page.Document.Body.AddEventListener("change", e => heard.Add($"change {e.Target.Id}"));
        var line = Parse("check", "t.html", "--check", "agree,tab-other");
        Assert.IsTrue(line.States.Apply(page.Document, out string error), error);
        Assert.IsTrue(Get(page, "agree").HasAttribute("checked"));
        Assert.IsTrue(Get(page, "tab-other").HasAttribute("checked"));
        Assert.IsFalse(Get(page, "tab-rules").HasAttribute("checked"), "The radio group moved to the checked one.");
        CollectionAssert.AreEquivalent(ExpectedCheckFiresEventsAndFollowsTheRadioGroup, heard);
    }

    [Test] public void UnknownNamesAreReportedWithTheFlag()
    {
        var page = Open("<div id=real></div>");
        Assert.IsFalse(Parse("render", "t.html", "-o", "o.png", "--show", "ghost").States.Apply(page.Document, out string shown), shown);
        StringAssert.Contains("--show ghost", shown);
        Assert.IsFalse(Parse("check", "t.html", "--class", "ghost:x").States.Apply(page.Document, out string classed), classed);
        StringAssert.Contains("--class ghost:x", classed);
        StringAssert.Contains("no <ghost> element", classed);
        Assert.IsFalse(Parse("check", "t.html", "--open", "real").States.Apply(page.Document, out string opened), opened);
        StringAssert.Contains("--open real", opened);
        Assert.IsFalse(Parse("check", "t.html", "--check", "real").States.Apply(page.Document, out string checkedIt), checkedIt);
        StringAssert.Contains("--check real", checkedIt);
        StringAssert.Contains("not a checkbox or radio button", checkedIt);
    }

    [Test] public void MalformedValuesDoNotParse()
    {
        Assert.IsFalse(CommandLine.TryParse(["render", "t.html", "-o", "o.png", "--class", "body"], out _));
        Assert.IsFalse(CommandLine.TryParse(["render", "t.html", "-o", "o.png", "--class", ":lesson"], out _));
        Assert.IsFalse(CommandLine.TryParse(["render", "t.html", "-o", "o.png", "--class", "body:"], out _));
        Assert.IsFalse(CommandLine.TryParse(["render", "t.html", "-o", "o.png", "--show", ""], out _));
        Assert.IsFalse(CommandLine.TryParse(["render", "t.html", "-o", "o.png", "--show", " , "], out _));
        Assert.IsFalse(CommandLine.TryParse(["texts", "folder", "-o", "o.txt", "--show", "x"], out _));
        Assert.IsFalse(CommandLine.TryParse(["reference", "-o", "o.md", "--check", "x"], out _));
    }

    [Test] public void RepeatedFlagsCollectInOrder()
    {
        var line = Parse("render", "t.html", "-o", "o.png", "--show", "a,b", "--show", "c", "--class", "x:one,y:two",
            "--open", "d", "--check", "e", "--check", "f");
        CollectionAssert.AreEqual(ExpectedRepeatedFlagsCollectInOrder, line.States.Shows);
        CollectionAssert.AreEqual(ExpectedRepeatedFlagsCollectInOrder2, line.States.Opens);
        CollectionAssert.AreEqual(ExpectedRepeatedFlagsCollectInOrder3, line.States.Checks);
        Assert.AreEqual(("x", "one"), line.States.Classes[0]);
        Assert.AreEqual(("y", "two"), line.States.Classes[1]);
        Assert.IsTrue(line.States.HasAny);
    }

    /// <summary>A mistake in the CSS is found on the plain page, not only with a state flag.</summary>
    [Test]
    public void CheckReportsCssMistakesWithoutAStateFlag()
    {
        string file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"htmlui-check-{System.Guid.NewGuid():N}.html");
        System.IO.File.WriteAllText(file, "<!doctype html><html><head><title>t</title><style>p { colr: red }</style></head><body><p>hi</p></body></html>");
        try { Assert.AreEqual(1, CheckCommand.Run(Parse("check", file))); }
        finally { System.IO.File.Delete(file); }
    }
}
