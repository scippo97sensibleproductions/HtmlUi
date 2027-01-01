#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HtmlUi.Dom;

namespace HtmlUi.Cli;

/// <summary>Writes diagnostics as plain lines, JSON, or SARIF for editors and CI annotations.</summary>
internal static class DiagnosticFormat
{
    /// <summary>Writes every diagnostic in the chosen format; returns true when any warning was seen.</summary>
    public static bool Write(DiagnosticBag diagnostics, string format, TextWriter output)
    {
        bool hasWarning = false;
        foreach (Diagnostic diagnostic in diagnostics.Items)
            if (diagnostic.Severity == DiagnosticSeverity.Warning) hasWarning = true;
        switch (format)
        {
            case "json": WriteJson(diagnostics, output); break;
            case "sarif": WriteSarif(diagnostics, output); break;
            default:
                foreach (Diagnostic diagnostic in diagnostics.Items) output.WriteLine(diagnostic.ToString());
                break;
        }
        return hasWarning;
    }

    private static void WriteJson(DiagnosticBag diagnostics, TextWriter output)
    {
        output.WriteLine("[");
        for (int i = 0; i < diagnostics.Items.Count; i++)
        {
            Diagnostic d = diagnostics.Items[i];
            string comma = i + 1 < diagnostics.Items.Count ? "," : "";
            output.WriteLine("  {"
                + $"\"severity\": {Quote(d.Severity == DiagnosticSeverity.Error ? "error" : "warning")}, "
                + $"\"code\": {Quote(d.Code)}, "
                + $"\"message\": {Quote(d.Message)}, "
                + $"\"hint\": {Quote(d.Hint)}, "
                + $"\"source\": {Quote(d.Source)}, "
                + $"\"line\": {d.Line.ToString(CultureInfo.InvariantCulture)}, "
                + $"\"column\": {d.Column.ToString(CultureInfo.InvariantCulture)}"
                + "}" + comma);
        }
        output.WriteLine("]");
    }

    private static void WriteSarif(DiagnosticBag diagnostics, TextWriter output)
    {
        var rules = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (Diagnostic d in diagnostics.Items)
            if (d.Code.Length > 0 && seen.Add(d.Code)) rules.Add(d.Code);
        var sb = new StringBuilder();
        sb.Append("{\"$schema\":\"https://raw.githubusercontent.com/oasis-tcs/sarif-spec/master/Schemata/sarif-schema-2.1.0.json\",\"version\":\"2.1.0\",\"runs\":[{");
        sb.Append("\"tool\":{\"driver\":{\"name\":\"htmlui\",\"informationUri\":\"https://github.com/Scippo97/HtmlUi\",\"rules\":[");
        for (int i = 0; i < rules.Count; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(CultureInfo.InvariantCulture, $"{{\"id\":{Quote(rules[i])}}}");
        }
        sb.Append("]},\"results\":[");
        bool first = true;
        foreach (Diagnostic d in diagnostics.Items)
        {
            if (d.Code.Length == 0) continue; // the truncation notice has no rule to name
            if (!first) sb.Append(',');
            first = false;
            string level = d.Severity == DiagnosticSeverity.Error ? "error" : "warning";
            sb.Append("{\"level\":").Append(Quote(level))
                .Append(",\"message\":{\"text\":").Append(Quote(HintSuffix(d))).Append('}');
            sb.Append(",\"ruleId\":").Append(Quote(d.Code)).Append(",\"locations\":[{\"physicalLocation\":{\"artifactLocation\":{\"uri\":").Append(Quote(d.Source)).Append('}');
            if (d.Line >= 1)
            {
                sb.Append(",\"region\":{\"startLine\":").Append(d.Line.ToString(CultureInfo.InvariantCulture));
                if (d.Column >= 1) sb.Append(",\"startColumn\":").Append(d.Column.ToString(CultureInfo.InvariantCulture));
                sb.Append('}');
            }
            sb.Append("}}]}");
        }
        sb.Append("]}]}");
        output.WriteLine(sb.ToString());
    }

    private static string HintSuffix(Diagnostic d) => d.Hint.Length > 0 ? d.Message + " (" + d.Hint + ")" : d.Message;

    internal static string Quote(string value)
    {
        var sb = new StringBuilder(value.Length + 2);
        sb.Append('"');
        foreach (char c in value)
        {
            switch (c)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    else sb.Append(c);
                    break;
            }
        }
        sb.Append('"');
        return sb.ToString();
    }
}
