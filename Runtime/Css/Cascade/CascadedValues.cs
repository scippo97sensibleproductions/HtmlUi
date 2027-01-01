#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Css;

/// <summary>The winning declaration of every longhand for one element. The instance is reused from element to element.</summary>
internal sealed class CascadedValues
{
    private readonly CompiledDeclaration[] winners = new CompiledDeclaration[PropertyTable.Longhands.Length];

    /// <summary>The winners by the Index of their longhand.</summary>
    public IReadOnlyList<CompiledDeclaration> Winners => winners;

    /// <summary>The winner for a longhand, which may be a shorthand that sets it; null when nothing does.</summary>
    public CompiledDeclaration this[LonghandHandler longhand] => winners[longhand.Index];

    /// <summary>Winning custom properties by name.</summary>
    public Dictionary<string, string> Variables { get; } = new(StringComparer.Ordinal);

    /// <summary>Indexes of the longhands that the keyframe of <see cref="SetToKeyframe"/> sets.</summary>
    public List<int> KeyframeSlots { get; } = [];

    /// <summary>
    /// The winners of an element with the declarations of a keyframe on top. Important declarations of the element
    /// stay, important ones in the keyframe are invalid, and a keyframe cannot change the animation itself.
    /// </summary>
    public void SetToKeyframe(CascadedValues element, DeclarationBlock keyframe)
    {
        element.winners.CopyTo(winners, 0);
        Variables.Clear();
        foreach (var pair in element.Variables) Variables[pair.Key] = pair.Value;
        foreach (var variable in keyframe.Variables)
        {
            if (variable.Important) continue;
            Variables[variable.Name] = variable.Value;
        }
        KeyframeSlots.Clear();
        // Properties that only reference a keyframe-set variable must animate too.
        foreach (var variable in keyframe.Variables)
        {
            if (variable.Important) continue;
            for (int i = 0; i < element.winners.Length; i++)
            {
                var w = element.winners[i];
                if (w is { HasVariables: true } && ReferencesVariable(w.Value, variable.Name)
                    && !PropertyTable.Longhands[i].Name.StartsWith("animation-", StringComparison.Ordinal)
                    && !KeyframeSlots.Contains(i)) KeyframeSlots.Add(i);
            }
        }
        foreach (var declaration in keyframe.Properties)
        {
            if (declaration.Important) continue;
            foreach (var longhand in LonghandsOf(declaration.Property))
            {
                if (element.winners[longhand.Index] is { Important: true }) continue;
                winners[longhand.Index] = declaration;
                if (!longhand.Name.StartsWith("animation-", StringComparison.Ordinal) && !KeyframeSlots.Contains(longhand.Index)) KeyframeSlots.Add(longhand.Index);
            }
        }
    }

    /// <summary>True when a declaration value references the variable as a whole name, so --a does not match --accent.</summary>
    private static bool ReferencesVariable(string value, string name)
    {
        for (int at = value.IndexOf(name, StringComparison.Ordinal); at >= 0; at = value.IndexOf(name, at + 1, StringComparison.Ordinal))
        {
            int after = at + name.Length;
            if (after >= value.Length || !(char.IsLetterOrDigit(value[after]) || value[after] is '-' or '_')) return true;
        }
        return false;
    }

    /// <summary>Runs the cascade. The blocks come weakest first; the style attribute may be null.</summary>
    public void Fill(List<MatchedBlock> blocks, DeclarationBlock? styleText)
    {
        Array.Clear(winners);
        Variables.Clear();

        ApplyBlocks(blocks, userAgent: true, important: false);
        ApplyBlocks(blocks, userAgent: false, important: false);
        if (styleText is not null) ApplyBlock(styleText, important: false);
        ApplyBlocks(blocks, userAgent: false, important: true);
        if (styleText is not null) ApplyBlock(styleText, important: true);
        ApplyBlocks(blocks, userAgent: true, important: true);
    }

    /// <summary>Writes the declarations of one origin and importance; the caller enumerates weakest first.</summary>
    private void ApplyBlocks(List<MatchedBlock> blocks, bool userAgent, bool important)
    {
        for (int i = 0; i < blocks.Count; i++)
        {
            MatchedBlock matched = blocks[i];
            if (matched.IsUserAgent == userAgent) ApplyBlock(matched.Block, important);
        }
    }

    /// <summary>Writes one block. Later declarations of the wanted importance overwrite earlier ones.</summary>
    private void ApplyBlock(DeclarationBlock block, bool important)
    {
        foreach (CompiledDeclaration declaration in block.Properties)
        {
            if (declaration.Important == important) ApplyDeclaration(declaration);
        }

        foreach (CustomProperty variable in block.Variables)
        {
            if (variable.Important == important) Variables[variable.Name] = variable.Value;
        }
    }

    /// <summary>A longhand writes its own slot; a shorthand writes the slot of each of its longhands.</summary>
    private void ApplyDeclaration(CompiledDeclaration declaration)
    {
        if (declaration.Property is LonghandHandler own) winners[own.Index] = declaration;
        else foreach (var longhand in LonghandsOf(declaration.Property)) winners[longhand.Index] = declaration;
    }

    /// <summary>The longhands a declaration writes: itself, or every slot of its shorthand.</summary>
    private static LonghandHandler[] LonghandsOf(PropertyHandler property)
        => property is ShorthandHandler shorthand ? shorthand.Longhands : [(LonghandHandler)property];
}
