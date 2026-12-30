using System.IO;
using System.Linq;
using HtmlUi.Css;
using HtmlUi.Engine;
using HtmlUi.Tests.Engine;
using NUnit.Framework;

namespace HtmlUi.Tests.Conformance;

/// <summary>The inventory example with the C# that the guide prints for it.</summary>
internal sealed class DragInventoryTests
{
    internal static UiPage Open()
    {
        var page = UiPage.Load("drag-inventory.html", new FolderLoader(Path.GetFullPath(Path.Combine(BrowserPage.Folder, "../../../../Documentation~/examples"))), new NoImages());
        foreach (var slot in page.Document.QuerySelectorAll(".slot"))
        {
            slot.AddEventListener("dragover", e =>
            {
                bool isFree = slot.QuerySelector(".item") == null;
                bool fits = slot.GetAttribute("data-accepts") is not { } kind || kind == e.Dragged.GetAttribute("data-kind");
                if (isFree && fits) e.PreventDefault();
            });
            slot.AddEventListener("drop", e => slot.AppendChild(e.Dragged));
        }
        page.SetViewport(1920, 1080);
        page.Update(0);
        Assert.IsEmpty(page.Diagnostics.Items.Select(static d => d.ToString()));
        return page;
    }

    private static void Play(UiPage page, params NavDirection[] way)
    {
        page.Grab();
        page.Update(0);
        foreach (var direction in way)
        {
            Assert.IsTrue(page.Navigate(direction), direction.ToString());
            page.Update(0);
        }
        page.Submit();
        page.Update(0);
    }

    [Test] public void AGamepadEquipsTheSword()
    {
        var page = Open();
        Assert.AreEqual("sword", page.FocusedElement.Id);
        Play(page, NavDirection.Right, NavDirection.Right, NavDirection.Right, NavDirection.Right);
        Assert.AreEqual("hand", page.Get("sword").ParentElement.Id);
        Assert.AreEqual("sword", page.FocusedElement.Id);
        Play(page, NavDirection.Left);
        Assert.AreEqual("hand", page.Get("sword").ParentElement.Id, "The potion lies there.");
        Play(page, NavDirection.Down);
        Assert.AreEqual("hand", page.Get("sword").ParentElement.Id, "A sword is no armor.");
        Assert.AreEqual("sword", page.FocusedElement.Id);
    }
}
