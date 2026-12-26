#nullable enable
namespace HtmlUi.Text;

/// <summary>Vertical metrics selected from hhea/OS/2 sources.</summary>
internal readonly record struct FontMetrics(float Ascender, float Descender, float LineGap)
{
    /// <summary>Selects hhea measurements, typo measurements when requested by the font, else win measurements when hhea is empty.</summary>
    internal static FontMetrics Choose(short hheaAscender, short hheaDescender, short hheaLineGap, Os2Metrics? os2, int unitsPerEm)
    {
        float scale = 1f / unitsPerEm;
        if (hheaAscender == 0 && hheaDescender == 0 && os2 is not null)
        {
            Os2Metrics win = os2.Value;
            return new FontMetrics(win.WinAscent * scale, -win.WinDescent * scale, 0f);
        }
        if (os2 is not null && os2.Value.UseTypoMetrics)
        {
            Os2Metrics typo = os2.Value;
            return new FontMetrics(typo.TypoAscender * scale, typo.TypoDescender * scale, typo.TypoLineGap * scale);
        }
        return new FontMetrics(hheaAscender * scale, hheaDescender * scale, hheaLineGap * scale);
    }
}
