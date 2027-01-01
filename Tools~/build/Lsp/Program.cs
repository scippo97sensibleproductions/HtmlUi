#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Lsp;

/// <summary>A tiny stdio language server over the engine's own parsers and registries: HtmlUi-aware diagnostics, completion and hover.</summary>
internal static class Program
{
    private static readonly Dictionary<string, string> Documents = new(StringComparer.Ordinal);
    private static readonly Stream Output = Console.OpenStandardOutput();
    private static readonly object Gate = new();
    private static bool shutdown;

    public static int Main()
    {
        using var input = new StreamReader(Console.OpenStandardInput(), Encoding.UTF8);
        string? line;
        while ((line = ReadHeaderLine(input)) != null)
        {
            int length = 0;
            if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase)
                && !int.TryParse(line.AsSpan("Content-Length:".Length).Trim(), out length)) length = 0;
            if (line.Length == 0) break;
            // (headers continue until the blank line; only Content-Length matters here)
            while ((line = ReadHeaderLine(input)) is { Length: > 0 } next) { }
            if (length <= 0) continue;
            char[] buffer = new char[length];
            int read = 0;
            while (read < length)
            {
                int chunk = input.Read(buffer, read, length - read);
                if (chunk <= 0) return 0;
                read += chunk;
            }
            Handle(new string(buffer));
        }
        return shutdown ? 0 : 1;
    }

    private static string? ReadHeaderLine(StreamReader input)
    {
        // Headers are ASCII; read byte-wise through the text reader is fine because bodies are UTF-8 JSON read by char count.
        return input.ReadLine();
    }

    private static void Handle(string json)
    {
        JsonObject? root;
        try { root = JsonNode.Parse(json) as JsonObject; }
        catch (JsonException) { return; }
        if (root == null) return;
        string method = root["method"]?.GetValue<string>() ?? "";
        JsonNode? id = root["id"];
        JsonObject parameters = root["params"] as JsonObject ?? new JsonObject();
        switch (method)
        {
            case "initialize":
                Reply(id, new JsonObject
                {
                    ["capabilities"] = new JsonObject
                    {
                        ["textDocumentSync"] = 1,
                        ["completionProvider"] = new JsonObject { ["triggerCharacters"] = new JsonArray("-", ".", ":") },
                        ["hoverProvider"] = true,
                    },
                    ["serverInfo"] = new JsonObject { ["name"] = "htmlui-lsp", ["version"] = "0.1.8" },
                });
                break;
            case "shutdown":
                shutdown = true;
                Reply(id, null);
                break;
            case "exit":
                Environment.Exit(shutdown ? 0 : 1);
                break;
            case "textDocument/didOpen":
            case "textDocument/didChange":
                {
                    var doc = parameters["textDocument"] as JsonObject;
                    string uri = doc?["uri"]?.GetValue<string>() ?? "";
                    string text = TextOf(parameters, method == "textDocument/didOpen");
                    if (uri.Length > 0) { Documents[uri] = text; Publish(uri, text); }
                    break;
                }
            case "textDocument/didClose":
                {
                    string uri = (parameters["textDocument"] as JsonObject)?["uri"]?.GetValue<string>() ?? "";
                    Documents.Remove(uri);
                    Notify("textDocument/publishDiagnostics", new JsonObject { ["uri"] = uri, ["diagnostics"] = new JsonArray() });
                    break;
                }
            case "textDocument/completion":
                Reply(id, Completion(parameters));
                break;
            case "textDocument/hover":
                Reply(id, Hover(parameters));
                break;
        }
    }

    private static string TextOf(JsonObject parameters, bool isOpen)
    {
        if (isOpen) return (parameters["textDocument"] as JsonObject)?["text"]?.GetValue<string>() ?? "";
        if (parameters["contentChanges"] is JsonArray { Count: > 0 } changes)
            return changes[^1]?["text"]?.GetValue<string>() ?? "";
        return "";
    }

    private static void Publish(string uri, string text)
    {
        var diagnostics = new DiagnosticBag();
        if (uri.EndsWith(".css", StringComparison.OrdinalIgnoreCase)) CompileStyle(text, uri, 1, diagnostics);
        else
        {
            Document document = HtmlParser.Parse(text, uri, diagnostics);
            foreach (Element element in document.Elements)
                if (element.TagName == "style") CompileStyle(element.TextContent, uri, element.SourceLine, diagnostics);
        }
        var items = new JsonArray();
        foreach (Diagnostic d in diagnostics.Items)
        {
            if (d.Code.Length == 0) continue;
            int line = Math.Max(0, d.Line - 1), column = Math.Max(0, d.Column - 1);
            string message = d.Hint.Length > 0 ? d.Message + " (" + d.Hint + ")" : d.Message;
            items.Add(new JsonObject
            {
                ["range"] = new JsonObject
                {
                    ["start"] = Point(line, column),
                    ["end"] = Point(line, column + 1),
                },
                ["severity"] = d.Severity == DiagnosticSeverity.Error ? 1 : 2,
                ["code"] = d.Code,
                ["source"] = "htmlui",
                ["message"] = message,
            });
        }
        Notify("textDocument/publishDiagnostics", new JsonObject { ["uri"] = uri, ["diagnostics"] = items });
    }

    /// <summary>Parses a stylesheet and compiles its declarations, where unknown properties and bad values are reported.</summary>
    private static void CompileStyle(string css, string source, int firstLine, DiagnosticBag diagnostics)
    {
        Stylesheet sheet = CssParser.Parse(css, source, firstLine, diagnostics);
        var compiler = new DeclarationCompiler(diagnostics);
        foreach (StyleRule rule in sheet.Rules) compiler.Compile(rule.Declarations);
    }

    private static JsonObject? Completion(JsonObject parameters)
    {
        if (!TryDocumentAt(parameters, out string text, out int offset)) return null;
        string before = text[..offset];
        int tokenStart = before.Length;
        while (tokenStart > 0 && (char.IsLetterOrDigit(before[tokenStart - 1]) || before[tokenStart - 1] is '-' or ':' or '.')) tokenStart--;
        string token = before[tokenStart..];
        var items = new JsonArray();
        if (token.StartsWith(':'))
        {
            foreach (string name in SelectorNames.Names)
                items.Add(new JsonObject { ["label"] = ":" + name, ["detail"] = "pseudo-class" });
            return List(items);
        }
        bool inBlock = before.LastIndexOf('{') > before.LastIndexOf('}');
        if (inBlock)
        {
            foreach (PropertyDefinition property in PropertyRegistry.All)
                items.Add(new JsonObject { ["label"] = property.Name, ["detail"] = property.Syntax });
        }
        else
        {
            foreach (string name in SelectorNames.Names)
                items.Add(new JsonObject { ["label"] = ":" + name, ["detail"] = "pseudo-class" });
            foreach (PropertyDefinition property in PropertyRegistry.All)
                items.Add(new JsonObject { ["label"] = property.Name, ["detail"] = property.Syntax });
        }
        return List(items);
        static JsonObject List(JsonArray items) => new() { ["isIncomplete"] = false, ["items"] = items };
    }

    private static JsonObject? Hover(JsonObject parameters)
    {
        if (!TryDocumentAt(parameters, out string text, out int offset)) return null;
        int start = offset, end = offset;
        while (start > 0 && (char.IsLetterOrDigit(text[start - 1]) || text[start - 1] is '-' or ':')) start--;
        while (end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] is '-' or ':')) end++;
        if (end <= start) return null;
        string word = text[start..end].Trim(':');
        string markdown;
        if (PropertyRegistry.TryGet(word, out PropertyDefinition? property) && property != null)
        {
            markdown = $"**{property.Name}** `{property.Syntax}`\n\n{property.Description}\n\nInitial: `{property.Initial}`"
                + (property.Inherited ? " · inherited" : "") + (property.Animatable ? " · animatable" : "")
                + $"\n\n```css\n{property.Example}\n```";
        }
        else if (SelectorNames.Names.Contains(word)) markdown = $"Pseudo-class-supported: `:{word}`";
        else return null;
        return new JsonObject
        {
            ["contents"] = new JsonObject { ["kind"] = "markdown", ["value"] = markdown },
            ["range"] = RangeOf(text, start, end),
        };
    }

    private static bool TryDocumentAt(JsonObject parameters, out string text, out int offset)
    {
        text = "";
        offset = 0;
        var doc = parameters["textDocument"] as JsonObject;
        string uri = doc?["uri"]?.GetValue<string>() ?? "";
        if (!Documents.TryGetValue(uri, out string? found)) return false;
        text = found;
        var position = parameters["position"] as JsonObject;
        int line = position?["line"]?.GetValue<int>() ?? 0;
        int character = position?["character"]?.GetValue<int>() ?? 0;
        int current = 0;
        for (int i = 0; i < text.Length && current < line; i++) if (text[i] == '\n') current++;
        int lineStart = 0;
        for (int i = 0; i < text.Length && current > 0; i++)
            if (text[i] == '\n') { lineStart = i + 1; current--; }
        offset = Math.Clamp(lineStart + character, 0, text.Length);
        return true;
    }

    private static JsonObject RangeOf(string text, int start, int end)
    {
        static (int Line, int Col) At(string t, int index)
        {
            int line = 0, col = 0;
            for (int i = 0; i < index && i < t.Length; i++) { if (t[i] == '\n') { line++; col = 0; } else col++; }
            return (line, col);
        }
        var (sl, sc) = At(text, start);
        var (el, ec) = At(text, end);
        return new JsonObject { ["start"] = Point(sl, sc), ["end"] = Point(el, ec) };
    }

    private static JsonObject Point(int line, int character)
        => new() { ["line"] = line, ["character"] = character };

    private static void Reply(JsonNode? id, JsonNode? result)
    {
        var message = new JsonObject { ["jsonrpc"] = "2.0" };
        if (id != null) message["id"] = id.DeepClone();
        message["result"] = result;
        Send(message);
    }

    private static void Notify(string method, JsonObject parameters)
        => Send(new JsonObject { ["jsonrpc"] = "2.0", ["method"] = method, ["params"] = parameters });

    private static void Send(JsonObject message)
    {
        byte[] body = Encoding.UTF8.GetBytes(message.ToJsonString());
        string header = $"Content-Length: {body.Length}\r\n\r\n";
        byte[] headerBytes = Encoding.ASCII.GetBytes(header);
        lock (Gate)
        {
            Output.Write(headerBytes, 0, headerBytes.Length);
            Output.Write(body, 0, body.Length);
            Output.Flush();
        }
    }
}
