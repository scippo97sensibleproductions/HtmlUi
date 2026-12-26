#nullable enable
namespace HtmlUi.Unity;

/// <summary>Delays a reload until change events stop for a settle interval.</summary>
internal sealed class ChangeDebounce
{
    internal const double ReloadDelaySeconds = 0.15;

    private long lastSeen;
    private double lastChangeAt;
    private bool armed;

    /// <summary>Feeds the current change counter; returns true when a reload is due.</summary>
    public bool Poll(long changeCounter, double nowSeconds)
    {
        if (!armed || changeCounter != lastSeen)
        {
            armed = true;
            lastSeen = changeCounter;
            lastChangeAt = nowSeconds;
            return false;
        }
        return nowSeconds - lastChangeAt >= ReloadDelaySeconds;
    }

    /// <summary>Forgets pending changes after a reload fired.</summary>
    public void Reset(long changeCounter)
    {
        armed = false;
        lastSeen = changeCounter;
        lastChangeAt = 0.0;
    }
}
