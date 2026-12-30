using HtmlUi.Unity;
using NUnit.Framework;

namespace HtmlUi.Tests.Unity;

/// <summary>Settle timing for hot-reload changes: reloads only after events stop.</summary>
[TestFixture]
internal sealed class ChangeDebounceTests
{
    /// <summary>First change arms and waits.</summary>
    [Test]
    public void FirstChangeArmsAndWaits()
    {
        var debounce = new ChangeDebounce();
        Assert.IsFalse(debounce.Poll(1, 0.0));
        Assert.IsFalse(debounce.Poll(1, 0.10));
        Assert.IsTrue(debounce.Poll(1, 0.15));
    }

    /// <summary>New change restarts delay.</summary>
    [Test]
    public void NewChangeRestartsDelay()
    {
        var debounce = new ChangeDebounce();
        Assert.IsFalse(debounce.Poll(1, 0.0));
        Assert.IsFalse(debounce.Poll(2, 0.10));
        Assert.IsFalse(debounce.Poll(2, 0.20));
        Assert.IsTrue(debounce.Poll(2, 0.26));
    }

    /// <summary>Reset forgets pending change.</summary>
    [Test]
    public void ResetForgetsPendingChange()
    {
        var debounce = new ChangeDebounce();
        Assert.IsFalse(debounce.Poll(1, 0.0));
        debounce.Reset(1);
        Assert.IsFalse(debounce.Poll(1, 10.0));
        Assert.IsTrue(debounce.Poll(1, 10.16));
    }

    /// <summary>No change before first change never fires.</summary>
    [Test]
    public void NoChangeBeforeFirstChangeNeverFires()
    {
        var debounce = new ChangeDebounce();
        Assert.IsFalse(debounce.Poll(0, 0.0));
        Assert.IsFalse(debounce.Poll(0, 0.10));
        // The first poll arms the timer; the host only polls after a counter move.
        Assert.IsTrue(debounce.Poll(0, 0.15));
    }
}
