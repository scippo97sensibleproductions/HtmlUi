#nullable enable
using System;
using System.Collections.Generic;
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>Checks declarations once and reports what is wrong with them.</summary>
internal sealed class DeclarationCompiler(DiagnosticBag diagnostics)
{
    /// <summary>Takes the values that are tried out; nobody reads it afterwards.</summary>
    private readonly ComputedStyle trial = ComputedStyle.Initial(Color4.Black);

    /// <summary>Compiles each declaration in order, dropping the ones the engine cannot use.</summary>
    public DeclarationBlock Compile(IReadOnlyList<Declaration> declarations)
    {
        var properties = new List<CompiledDeclaration>();
        var variables = new List<CustomProperty>();
        foreach (Declaration declaration in declarations)
            CompileOne(declaration, properties, variables);
        return new DeclarationBlock(properties.ToArray(), variables.ToArray());
    }

    /// <summary>Compiles one declaration: custom properties pass through, wide keywords and var() values defer, the rest are tried once.</summary>
    private void CompileOne(Declaration declaration, List<CompiledDeclaration> properties, List<CustomProperty> variables)
    {
        string? name = declaration.Property;
        string? value = declaration.Value;
        if (name.StartsWith("--", StringComparison.Ordinal))
        {
            variables.Add(new CustomProperty(name, value.Trim(), declaration.Important));
            return;
        }
        if (!PropertyTable.TryGet(name, out PropertyHandler? handler))
        {
            ReportUnknown(declaration);
            return;
        }
        CssWideKeyword keyword = KeywordOf(value);
        if (keyword != CssWideKeyword.None)
        {
            properties.Add(Make(handler, declaration, keyword, false));
            return;
        }
        if (VariableResolver.ContainsVariable(value))
        {
            // LimitOf needs a substituted value; report generically when the handler declares a limit.
            if (handler.LimitOf != null)
                CssReports.PartlySupported(diagnostics, declaration.Source, name, value, "the value uses var() and is only partly checked", declaration.Line, declaration.Column);
            properties.Add(Make(handler, declaration, CssWideKeyword.None, true));
            return;
        }
        if (!handler.TryApply(trial, value, new ValueContext(16f, 16f, 1000f, 1000f, Color4.Black)))
        {
            CssReports.InvalidValue(diagnostics, declaration.Source, name, value,
                $"use {handler.Syntax}, for example {handler.Example}", declaration.Line, declaration.Column);
            return;
        }
        if (handler.LimitOf?.Invoke(trial) is { } limit)
            CssReports.PartlySupported(diagnostics, declaration.Source, name, value, limit, declaration.Line, declaration.Column);
        properties.Add(Make(handler, declaration, CssWideKeyword.None, false));
    }

    /// <summary>Reports an unknown property name: silently for harmless ones, with an alternative or nearest-name hint otherwise.</summary>
    private void ReportUnknown(Declaration declaration)
    {
        string? name = declaration.Property;
        if (UnsupportedProperties.IsHarmless(name)) return;
        if (UnsupportedProperties.AlternativeTo(name) is { } alternative)
        {
            CssReports.UnsupportedProperty(diagnostics, declaration.Source, name, alternative, declaration.Line, declaration.Column);
            return;
        }
        string? suggestion = PropertyRegistry.Suggest(name);
        string hint = suggestion is null ? string.Empty : $"did you mean '{suggestion}'?";
        CssReports.UnknownProperty(diagnostics, declaration.Source, name, hint, declaration.Line, declaration.Column);
    }

    /// <summary>The CSS-wide keyword of a value, or None.</summary>
    private static CssWideKeyword KeywordOf(string value)
    {
        string trimmed = value.Trim();
        if (trimmed.Equals("inherit", StringComparison.OrdinalIgnoreCase)) return CssWideKeyword.Inherit;
        if (trimmed.Equals("initial", StringComparison.OrdinalIgnoreCase)) return CssWideKeyword.Initial;
        if (trimmed.Equals("unset", StringComparison.OrdinalIgnoreCase)) return CssWideKeyword.Unset;
        return CssWideKeyword.None;
    }

    /// <summary>Builds the compiled form, keeping the source declaration for later per-element messages.</summary>
    private static CompiledDeclaration Make(PropertyHandler handler, Declaration source, CssWideKeyword keyword, bool hasVariables) => new()
    {
        Property = handler,
        Value = source.Value,
        Important = source.Important,
        Keyword = keyword,
        HasVariables = hasVariables,
        Source = source,
    };
}
