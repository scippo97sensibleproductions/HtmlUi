using System;
using System.Collections.Generic;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Engine;
using NUnit.Framework;

namespace HtmlUi.Tests.Engine;

/// <summary>Finding elements and copying templates from code.</summary>
internal sealed class PageElementsTests
{
    /// <summary>Open.</summary>
    private static UiPage Open(string body)
        => UiPage.Load("t.html", new MemoryLoader().Add("t.html", $"<!doctype html><html><head><title>t</title></head><body>{body}</body></html>"), new NoImages());

    [Test] public void MissingIdNamesTheOneThatWasMeant()
    {
        var page = Open("<button id=play>Play</button>");
        Assert.AreEqual("button", page.Get("play").TagName);
        StringAssert.Contains("Did you mean \"play\"?", Assert.Throws<KeyNotFoundException>(() => page.Get("plya")).Message);
    }

    [Test] public void TemplateCopiesAreIndependent()
    {
        var page = Open("<ul id=list></ul><template id=row><li class=row><span class=name>?</span></li></template>");
        foreach (string name in new[] { "Ann", "Bo" }) page.AddFromTemplate("row", page.Get("list")).QuerySelector(".name").TextContent = name;
        Assert.AreEqual("AnnBo", page.Get("list").TextContent);
        Assert.AreEqual("?", page.Get("row").TextContent);
    }

    /// <summary>Wrong templates are refused.</summary>
    [TestCase("<div id=row><p></p></div>")]
    [TestCase("<template id=row><p></p><p></p></template>")]
    [TestCase("<template id=row></template>")]
    public void WrongTemplatesAreRefused(string body)
    {
        var page = Open(body);
        Assert.Throws<InvalidOperationException>(() => page.AddFromTemplate("row", page.Document.Body));
    }

    [Test] public void OnClickAndHidden()
    {
        var page = Open("<button id=a>A</button>");
        int clicks = 0;
        page.Get("a").OnClick(() => clicks++);
        page.Update(0);
        page.Focus(page.Get("a"));
        page.Submit();
        page.Get("a").Hidden = true;
        page.Update(0);
        page.Submit();
        Assert.AreEqual(1, clicks);
        Assert.IsNull(page.FocusedElement);
    }

    [Test] public void ElementsNestedVeryDeeplyByCodeDoNotEndTheProgram()
    {
        var page = Open("<div id=\"top\"></div>");
        var inner = page.Document.GetElementById("top");
        for (int i = 0; i < 20000; i++)
        {
            var next = page.Document.CreateElement("div");
            inner.AppendChild(next);
            inner = next;
        }
        Assert.DoesNotThrow(() => page.Update(1));
    }
}
