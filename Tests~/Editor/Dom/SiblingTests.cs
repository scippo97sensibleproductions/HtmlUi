using System.Diagnostics;
using System.Linq;
using System.Text;
using HtmlUi.Dom;
using NUnit.Framework;

namespace HtmlUi.Tests.Dom;

public sealed class SiblingTests
{
    /// <summary>Siblings skip text and follow changes.</summary>
    [Test]
    public void Siblings_skip_text_and_follow_changes()
    {
        Document page = HtmlParser.Parse("<p id=a></p>x<p id=b></p>y<p id=c></p>", "t", null);
        Element a = page.GetElementById("a"), b = page.GetElementById("b"), c = page.GetElementById("c");
        Assert.That(page.Body.FirstElementChild, Is.SameAs(a));
        Assert.That(c.PreviousElementSibling, Is.SameAs(b));
        page.Body.InsertBefore(c, a);
        Assert.That(new[] { c.NextElementSibling, a.NextElementSibling, b.NextElementSibling }, Is.EqualTo(new[] { a, b, null }));
        b.Remove();
        Assert.That(b.PreviousElementSibling, Is.Null);
        Assert.That(a.NextElementSibling, Is.Null);
    }

    /// <summary>Wide trees walk and register repeated ids quickly.</summary>
    [Test]
    public void Wide_trees_walk_and_register_repeated_ids_quickly()
    {
        var clock = Stopwatch.StartNew();
        Document page = HtmlParser.Parse(new StringBuilder().Insert(0, "<i id=x></i>", 20000).ToString(), "t", null);
        int count = 0;
        for (Element e = page.Body.FirstElementChild; e != null; e = e.NextElementSibling) count++;
        for (Element e = page.Body.ChildElements.Last(); e != null; e = e.PreviousElementSibling) count++;
        Assert.That(count, Is.EqualTo(40000));
        Assert.That(page.GetElementById("x"), Is.SameAs(page.Body.FirstElementChild));
        Assert.That(clock.ElapsedMilliseconds, Is.LessThan(1000));
    }

    /// <summary>Page end tags in a fragment do no harm.</summary>
    [Test]
    public void Page_end_tags_in_a_fragment_do_no_harm()
    {
        Document page = HtmlParser.Parse("<div id=d></div>", "t", null);
        page.GetElementById("d").InnerHtml = "<b>1</b></head></body></html><i>2</i>";
        Assert.That(page.GetElementById("d").TextContent, Is.EqualTo("12"));
    }
}
