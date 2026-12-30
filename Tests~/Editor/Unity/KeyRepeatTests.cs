using HtmlUi.Engine;
using HtmlUi.Unity;
using NUnit.Framework;

namespace HtmlUi.Tests.Unity;

/// <summary>Timing of held caret keys.</summary>
internal sealed class KeyRepeatTests
{
    [Test] public void HeldKeyActsAtOnceThenRepeatsAfterADelay()
    {
        var repeat = new KeyRepeat();
        Assert.AreEqual(EditKey.Left, repeat.Poll(EditKey.Left, 10));
        Assert.IsNull(repeat.Poll(EditKey.Left, 10.3));
        Assert.AreEqual(EditKey.Left, repeat.Poll(EditKey.Left, 10.41));
        Assert.IsNull(repeat.Poll(EditKey.Left, 10.42));
        Assert.AreEqual(EditKey.Left, repeat.Poll(EditKey.Left, 10.46));
    }

    [Test] public void AnotherKeyOrANewPressActsAtOnce()
    {
        var repeat = new KeyRepeat();
        repeat.Poll(EditKey.Left, 0);
        Assert.AreEqual(EditKey.Backspace, repeat.Poll(EditKey.Backspace, 0.01));
        Assert.IsNull(repeat.Poll(null, 0.02));
        Assert.AreEqual(EditKey.Backspace, repeat.Poll(EditKey.Backspace, 0.03));
    }
}
