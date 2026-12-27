; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
CUSTOM001 | Maintainability | Warning | MaxFileLinesAnalyzer (soft limit, default 600 lines)
CUSTOM002 | Maintainability | Error | MaxFileLinesAnalyzer (hard limit, default 1200 lines)
