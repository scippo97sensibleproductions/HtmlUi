using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Tests.Engine;
using NUnit.Framework;

namespace HtmlUi.Tests.Conformance;

/// <summary>The examples of the guide work as they are printed.</summary>
internal sealed class GuideTests
{
    /// <summary>Guide text, read from the repository.</summary>
    private static string Guide => File.ReadAllText(Path.Combine(BrowserPage.Folder, "../../../../Documentation~/guide.md"));

    /// <summary>Every ```html block of the guide, named by its title.</summary>
    private static IEnumerable<TestCaseData> Pages()
    {
        foreach (Match block in Regex.Matches(Guide.ReplaceLineEndings("\n"), "```html\n(.*?)```", RegexOptions.Singleline))
            yield return new TestCaseData(block.Groups[1].Value).SetName("Guide page " + Regex.Match(block.Value, "<title>(.*?)</title>").Groups[1].Value);
    }

    /// <summary>Loads and lays out the guide example with the given title.</summary>
    private static UiPage Open(string title)
    {
        string html = Pages().Select(static p => (string)p.Arguments[0]).Single(p => p.Contains($"<title>{title}</title>", StringComparison.Ordinal));
        var page = UiPage.Load("t.html", new MemoryLoader().Add("t.html", html), new NoImages());
        page.SetViewport(1920, 1080);
        page.Update(0);
        return page;
    }

    /// <summary>Every guide example loads, updates twice and paints without a diagnostic.</summary>
    [TestCaseSource(nameof(Pages))]
    public void EveryPageLoadsWithoutAMessage(string html)
    {
        var page = UiPage.Load("t.html", new MemoryLoader().Add("t.html", html), new NoImages());
        page.SetViewport(1920, 1080);
        page.Update(0);
        page.Update(1);
        Assert.IsEmpty(page.Diagnostics.Items.Select(static d => d.ToString()));
        Assert.Greater(page.DisplayList.VertexCount, 0);
    }

    /// <summary>The pause example: autofocus lands on Resume, Escape clicks it (data-cancel).</summary>
    [Test] public void PauseMenuGoesBackWithEscape()
    {
        var page = Open("Pause");
        int resumed = 0;
        page.Get("resume").OnClick(() => resumed++);
        Assert.AreEqual("resume", page.FocusedElement.Id);
        page.Navigate(NavDirection.Down);
        Assert.AreEqual("quit", page.FocusedElement.Id);
        page.Cancel();
        Assert.AreEqual(1, resumed);
    }

    /// <summary>The dialog example: show-modal takes focus, Escape closes and restores it.</summary>
    [Test] public void DialogOpensClosesAndGivesTheFocusBack()
    {
        var page = Open("Dialog");
        page.Navigate(NavDirection.Down);
        var opener = page.FocusedElement;
        page.Submit();
        page.Update(1);
        Assert.AreEqual("stay", page.FocusedElement.Id);
        page.Cancel();
        page.Update(2);
        Assert.IsFalse(page.Get("sure").HasAttribute("open"));
        Assert.AreSame(opener, page.FocusedElement);
    }

    /// <summary>The list example with the code of the guide, complete and virtual with the row height that the guide names.</summary>
    [Test] public void PlayersCanBeListed([Values] bool isVirtual)
    {
        var page = Open("Players");
        static void Fill(Element row, int player) => row.QuerySelector(".name").TextContent = "Player " + player;
        var list = isVirtual
            ? page.AddVirtualList("player", page.Get("players"), 60, static (int p) => p, Fill)
            : page.AddList("player", page.Get("players"), static (int p) => p, Fill);
        list.Update(Enumerable.Range(0, 100));
        page.Update(1);
        Assert.IsTrue(list.ScrollTo(70));
        page.Update(2);
        Assert.AreEqual("Player 70", list.RowOf(70).QuerySelector(".name").TextContent);
        Assert.IsEmpty(page.Diagnostics.Items.Select(static d => d.ToString()));
    }

    /// <summary>Every diagnostic code used in Runtime/ appears in the guide's message table.</summary>
    [Test] public void EveryMessageCodeIsExplained()
    {
        string sources = Path.Combine(BrowserPage.Folder, "../../../../Runtime");
        var codes = Directory.EnumerateFiles(sources, "*.cs", SearchOption.AllDirectories)
            .SelectMany(static f => Regex.Matches(File.ReadAllText(f), "\"([A-Z]{3,5}\\d{3})\"")).Select(static m => m.Groups[1].Value).Distinct();
        string guide = Guide;
        Assert.IsEmpty(codes.Where(c => !guide.Contains(c, StringComparison.Ordinal)));
    }

    /// <summary>Every diagnostic code in Runtime/ also appears on the site's Diagnostics page (which GuideTests cannot see).</summary>
    [Test] public void EveryMessageCodeIsOnTheSite()
    {
        string sources = Path.Combine(BrowserPage.Folder, "../../../../Runtime");
        var codes = Directory.EnumerateFiles(sources, "*.cs", SearchOption.AllDirectories)
            .SelectMany(static f => Regex.Matches(File.ReadAllText(f), "\"([A-Z]{3,5}\\d{3})\"")).Select(static m => m.Groups[1].Value).Distinct();
        string site = File.ReadAllText(Path.Combine(BrowserPage.Folder, "../../../../Documentation~/site/src/pages/Diagnostics.tsx"));
        Assert.IsEmpty(codes.Where(c => !site.Contains($"'{c}'", StringComparison.Ordinal)));
    }

    /// <summary>The site's package version matches the product version.</summary>
    [Test] public void SiteVersionMatchesProductVersion()
    {
        string root = Path.Combine(BrowserPage.Folder, "../../../../package.json");
        string site = Path.Combine(BrowserPage.Folder, "../../../../Documentation~/site/package.json");
        string rootVersion = Regex.Match(File.ReadAllText(root), "\"version\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
        string siteVersion = Regex.Match(File.ReadAllText(site), "\"version\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
        Assert.AreEqual(rootVersion, siteVersion);
    }
}
