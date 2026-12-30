using HtmlUi.Engine;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>Translation files, and which texts of a page they reach.</summary>
internal sealed class TranslationTests
{
    private static readonly string[] ExpectedReadsOneTextPerLine = new[] { "EMPTY" };
    private static readonly string[] ExpectedCollectsEveryReadableTextOnce = new[] { "PLAY", "Search lobbies" };
    private const string File = "\uFEFF# Italiano\r\nPLAY = GIOCA\r\nSearch lobbies = Cerca\nA = B = C\nEMPTY\n\nTwo lines = Due righe";

    /// <summary>Open.</summary>
    private static UiPage Open(string body)
    {
        var loader = new MemoryLoader().Add("t.html", "<!doctype html><html><head><title>PLAY</title></head><body>" + body + "</body></html>");
        return UiPage.Load("t.html", loader, new NoImages());
    }

    /// <summary>Reads one text per line.</summary>
    [Test]
    public void ReadsOneTextPerLine()
    {
        TranslationTable table = TranslationTable.Parse(File);
        Assert.AreEqual(4, table.Texts.Count);
        Assert.AreEqual(ExpectedReadsOneTextPerLine, table.BadLines);
        Assert.AreEqual("GIOCA", table.Translate("PLAY"));
        Assert.AreEqual("B = C", table.Translate("A"));
    }

    /// <summary>An unknown text stays as it is.</summary>
    [Test]
    public void AnUnknownTextStaysAsItIs()
    {
        TranslationTable table = TranslationTable.Parse(File);
        Assert.AreEqual("QUIT", table.Translate("QUIT"));
        Assert.AreEqual("", table.Translate(""));
        Assert.IsNull(table.Translate(null));
        Assert.AreEqual("PLAY", TranslationTable.Parse(null).Translate("PLAY"));
    }

    /// <summary>Line breaks in the page do not matter and outer spaces stay.</summary>
    [Test]
    public void LineBreaksInThePageDoNotMatterAndOuterSpacesStay()
    {
        Assert.AreEqual(" Due righe\n", TranslationTable.Parse(File).Translate(" Two\n   lines\n"));
    }

    /// <summary>Translates texts attributes and templates.</summary>
    [Test]
    public void TranslatesTextsAttributesAndTemplates()
    {
        UiPage page = Open("<button id=a><i>x</i>PLAY</button><input id=b placeholder='Search lobbies'><template id=t><p>PLAY</p></template><p id=k data-keep-text>PLAY</p>");
        PageTexts.Translate(page.Document, TranslationTable.Parse(File));
        Assert.AreEqual("xGIOCA", page.Document.GetElementById("a").TextContent);
        Assert.AreEqual("Cerca", page.Document.GetElementById("b").GetAttribute("placeholder"));
        Assert.AreEqual("PLAY", page.Document.GetElementById("k").TextContent);
        StringAssert.Contains("GIOCA", page.Document.GetElementById("t").InnerHtml);
    }

    /// <summary>Collects every readable text once.</summary>
    [Test]
    public void CollectsEveryReadableTextOnce()
    {
        UiPage page = Open("<p>PLAY</p><p>PLAY</p><p>12:30</p><style>p{}</style><input placeholder='Search lobbies'><p data-keep-text>Name</p>");
        CollectionAssert.AreEqual(ExpectedCollectsEveryReadableTextOnce, PageTexts.Collect(page.Document));
    }

    /// <summary>The text on an input button is translated but not what a player typed.</summary>
    [Test]
    public void TheTextOnAnInputButtonIsTranslatedButNotWhatAPlayerTyped()
    {
        UiPage page = Open("<input id=a type=submit value=PLAY><input id=b type=text value=PLAY>");
        PageTexts.Translate(page.Document, TranslationTable.Parse(File));
        Assert.AreEqual("GIOCA", page.Document.GetElementById("a").GetAttribute("value"));
        Assert.AreEqual("PLAY", page.Document.GetElementById("b").GetAttribute("value"));
    }
}
