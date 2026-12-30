#nullable enable
using System;
using System.Collections.Immutable;
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace HtmlUi.Analyzers;

/// <summary>
/// Reports CUSTOM001 (warning, default 600 lines) when a source file exceeds the
/// soft line limit and CUSTOM002 (error, default 1200 lines) when it exceeds the
/// hard line limit. Limits are overridable via .editorconfig keys
/// dotnet_diagnostic.CUSTOM001.max_lines / dotnet_diagnostic.CUSTOM002.max_lines.
/// Count is the total line count (including blanks/comments).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MaxFileLinesAnalyzer : DiagnosticAnalyzer
{
    /// <summary>Diagnostic id for the soft file-line-limit rule.</summary>
    public const string DiagnosticId = "CUSTOM001";

    /// <summary>Diagnostic id for the hard file-line-limit rule.</summary>
    public const string HardDiagnosticId = "CUSTOM002";

    private const int DefaultMaxLines = 600;
    private const int DefaultHardMaxLines = 1200;
    private const string ConfigKey = "dotnet_diagnostic.CUSTOM001.max_lines";
    private const string HardConfigKey = "dotnet_diagnostic.CUSTOM002.max_lines";

    private static readonly DiagnosticDescriptor Rule = new(
        id: DiagnosticId,
        title: "File exceeds maximum line limit",
        messageFormat: "File '{0}' has {1} lines, which exceeds the maximum allowed {2} lines",
        category: "Maintainability",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor HardRule = new(
        id: HardDiagnosticId,
        title: "File exceeds hard maximum line limit",
        messageFormat: "File '{0}' has {1} lines, which exceeds the maximum allowed {2} lines",
        category: "Maintainability",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule, HardRule);

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        if (context == null) throw new ArgumentNullException(nameof(context));
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(AnalyzeSyntaxTree);
    }

    private static void AnalyzeSyntaxTree(SyntaxTreeAnalysisContext context)
    {
        if (!context.Tree.TryGetText(out SourceText? sourceText)) return;
        int lineCount = sourceText.Lines.Count;
        string fileName = Path.GetFileName(context.Tree.FilePath);

        int hardMaxLines = GetMaxLines(context, HardConfigKey, DefaultHardMaxLines);
        if (lineCount > hardMaxLines)
        {
            TextLine hardOffendingLine = sourceText.Lines[hardMaxLines];
            var hardLocation = Location.Create(context.Tree, hardOffendingLine.Span);
            context.ReportDiagnostic(Diagnostic.Create(HardRule, hardLocation, fileName, lineCount, hardMaxLines));
            return;
        }

        int maxLines = GetMaxLines(context, ConfigKey, DefaultMaxLines);
        if (lineCount <= maxLines) return;
        TextLine offendingLine = sourceText.Lines[maxLines];
        var location = Location.Create(context.Tree, offendingLine.Span);
        context.ReportDiagnostic(Diagnostic.Create(Rule, location, fileName, lineCount, maxLines));
    }

    private static int GetMaxLines(SyntaxTreeAnalysisContext context, string configKey, int defaultMaxLines)
    {
        var options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(context.Tree);
        if (options.TryGetValue(configKey, out string? value) && int.TryParse(value, out int customMax) && customMax > 0)
            return customMax;
        return defaultMaxLines;
    }
}
