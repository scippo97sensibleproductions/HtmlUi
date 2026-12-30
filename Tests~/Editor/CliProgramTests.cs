using System.IO;
using HtmlUi.Cli;
using NUnit.Framework;

namespace HtmlUi.Tests.Cli;

/// <summary>The page and root folder the CLI resolves from the current folder.</summary>
internal sealed class CliProgramTests
{
    private static readonly string TempRoot = Path.Combine(Path.GetTempPath(), "htmlui-cli-test");

    /// <summary>A page under ui/&lt;screen&gt; resolves against the ui folder, so ../shared links stay inside.</summary>
    [Test]
    public void PageUnderUiResolvesAgainstUiFolder()
    {
        string ui = Path.Combine(TempRoot, "Assets", "StreamingAssets", "ui");
        string page = Path.Combine(ui, "main-menu", "main-menu.html");
        string relative = Program.PageRelativePath(TempRoot, page, "", out string root);
        Assert.AreEqual(ui, root);
        Assert.AreEqual("main-menu/main-menu.html", relative);
    }

    /// <summary>A page directly in ui/ resolves against ui/ itself.</summary>
    [Test]
    public void PageInUiResolvesAgainstUiFolder()
    {
        string ui = Path.Combine(TempRoot, "StreamingAssets", "ui");
        string page = Path.Combine(ui, "hello.html");
        string relative = Program.PageRelativePath(TempRoot, page, "", out string root);
        Assert.AreEqual(ui, root);
        Assert.AreEqual("hello.html", relative);
    }

    /// <summary>A page with no ui ancestor resolves against its own folder.</summary>
    [Test]
    public void PageOutsideUiResolvesAgainstItsFolder()
    {
        string dir = Path.Combine(TempRoot, "examples");
        string page = Path.Combine(dir, "menu.html");
        string relative = Program.PageRelativePath(TempRoot, page, "", out string root);
        Assert.AreEqual(dir, root);
        Assert.AreEqual("menu.html", relative);
    }

    /// <summary>An explicit --root wins over the ui ancestor rule.</summary>
    [Test]
    public void ExplicitRootWins()
    {
        string ui = Path.Combine(TempRoot, "other");
        string page = Path.Combine(TempRoot, "Assets", "StreamingAssets", "ui", "menu", "m.html");
        string relative = Program.PageRelativePath(TempRoot, page, ui, out string root);
        Assert.AreEqual(ui, root);
        Assert.AreEqual(Path.GetRelativePath(ui, page).Replace('\\', '/'), relative);
    }
}
