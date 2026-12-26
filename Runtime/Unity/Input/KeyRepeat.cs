#nullable enable
using HtmlUi.Engine;

namespace HtmlUi.Unity;

/// <summary>Repeats a held caret key after a short delay, like text fields everywhere.</summary>
internal sealed class KeyRepeat
{
    private const double DelaySeconds = 0.4;
    private const double IntervalSeconds = 0.035;

    private EditKey? held;
    private double nextAt;

    /// <summary>Returns the key when it should act now, else null.</summary>
    public EditKey? Poll(EditKey? key, double time)
    {
        bool isNew = key != held;
        held = key;
        if (key == null || !isNew && time < nextAt) return null;
        nextAt = time + (isNew ? DelaySeconds : IntervalSeconds);
        return key;
    }

    public void Reset() => held = null;
}
