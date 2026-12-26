#nullable enable
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Applies text-transform case changes while remembering whether the previous character belonged to a word.</summary>
internal sealed class TextCase
{
    private bool inWord;

    /// <summary>Returns the case-changed character, recording whether it belongs to a word for the next character.</summary>
    public char Next(char c, TextTransform transform)
    {
        char result = transform switch
        {
            TextTransform.Uppercase => char.ToUpperInvariant(c),
            TextTransform.Lowercase => char.ToLowerInvariant(c),
            TextTransform.Capitalize => Capitalize(c),
            _ => c,
        };
        inWord = IsWordCharacter(c);
        return result;
    }

    /// <summary>Ends the current word, for a forced break or an atomic box between characters.</summary>
    public void EndWord() => inWord = false;

    private char Capitalize(char c) => char.IsLetter(c) && !inWord ? char.ToUpperInvariant(c) : c;

    private static bool IsWordCharacter(char c) => char.IsLetterOrDigit(c) || c == '\'';
}
