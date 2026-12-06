using System.Collections;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Semestrovay.Framework.Templating;

/// <summary>
/// Небольшой серверный HTML-шаблонизатор.
/// Поддерживает {{Property}}, {{{RawHtml}}}, {{#each Items}}...{{/each}},
/// {{#if Condition}}...{{else}}...{{/if}}.
/// Обычные переменные HTML-кодируются; тройные фигурные скобки предназначены
/// только для уже подготовленной доверенной HTML-разметки.
/// </summary>
public static class TemplateEngine
{
    private static readonly Regex Tokenizer = new(@"(\{\{\{[\s\S]*?\}\}\}|\{\{[\s\S]*?\}\})", RegexOptions.Compiled);

    public static string Render(string template, object model)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(model);

        string[] tokens = Tokenizer.Split(template);
        int position = 0;
        List<Node> nodes = Parse(tokens, ref position, Array.Empty<string>(), out _);
        if (position != tokens.Length)
            throw new FormatException("Шаблон содержит незакрытый управляющий блок.");

        var scopes = new List<object> { model };
        var output = new System.Text.StringBuilder(template.Length + 128);
        RenderNodes(nodes, scopes, output);
        return output.ToString();
    }

    private static List<Node> Parse(string[] tokens, ref int position, string[] stopTokens, out string? stopToken)
    {
        var nodes = new List<Node>();
        stopToken = null;

        while (position < tokens.Length)
        {
            string token = tokens[position];
            if (!token.StartsWith("{{", StringComparison.Ordinal))
            {
                nodes.Add(new TextNode(token));
                position++;
                continue;
            }

            string command = token.Trim();
            if (stopTokens.Contains(command, StringComparer.Ordinal))
            {
                stopToken = command;
                position++;
                return nodes;
            }

            if (command.StartsWith("{{#each ", StringComparison.Ordinal) && command.EndsWith("}}", StringComparison.Ordinal))
            {
                string path = command[8..^2].Trim();
                if (path.Length == 0) throw new FormatException("У блока each не указано имя коллекции.");
                position++;
                List<Node> children = Parse(tokens, ref position, new[] { "{{/each}}" }, out string? end);
                if (end != "{{/each}}") throw new FormatException($"Не закрыт блок each '{path}'.");
                nodes.Add(new EachNode(path, children));
                continue;
            }

            if (command.StartsWith("{{#if ", StringComparison.Ordinal) && command.EndsWith("}}", StringComparison.Ordinal))
            {
                string path = command[6..^2].Trim();
                if (path.Length == 0) throw new FormatException("У блока if не указано условие.");
                position++;
                List<Node> whenTrue = Parse(tokens, ref position, new[] { "{{else}}", "{{/if}}" }, out string? branchEnd);
                List<Node> whenFalse = new();
                if (branchEnd == "{{else}}")
                {
                    whenFalse = Parse(tokens, ref position, new[] { "{{/if}}" }, out branchEnd);
                }
                if (branchEnd != "{{/if}}") throw new FormatException($"Не закрыт блок if '{path}'.");
                nodes.Add(new IfNode(path, whenTrue, whenFalse));
                continue;
            }

            if (command is "{{else}}" or "{{/if}}" or "{{/each}}")
                throw new FormatException($"Неожиданный управляющий токен {command}.");

            if (command.StartsWith("{{{", StringComparison.Ordinal) && command.EndsWith("}}}", StringComparison.Ordinal))
                nodes.Add(new ValueNode(command[3..^3].Trim(), Raw: true));
            else
                nodes.Add(new ValueNode(command[2..^2].Trim(), Raw: false));

            position++;
        }

        return nodes;
    }

    private static void RenderNodes(IEnumerable<Node> nodes, List<object> scopes, System.Text.StringBuilder output)
    {
        foreach (Node node in nodes)
        {
            switch (node)
            {
                case TextNode text:
                    output.Append(text.Value);
                    break;
                case ValueNode value:
                    object? resolved = Resolve(value.Path, scopes);
                    string textValue = Convert.ToString(resolved, CultureInfo.InvariantCulture) ?? string.Empty;
                    output.Append(value.Raw ? textValue : WebUtility.HtmlEncode(textValue));
                    break;
                case IfNode condition:
                    RenderNodes(IsTruthy(Resolve(condition.Path, scopes)) ? condition.WhenTrue : condition.WhenFalse, scopes, output);
                    break;
                case EachNode each:
                    if (Resolve(each.Path, scopes) is IEnumerable sequence && sequence is not string)
                    {
                        foreach (object? item in sequence)
                        {
                            if (item is null) continue;
                            scopes.Add(item);
                            RenderNodes(each.Children, scopes, output);
                            scopes.RemoveAt(scopes.Count - 1);
                        }
                    }
                    break;
            }
        }
    }

    private static object? Resolve(string path, List<object> scopes)
    {
        string[] segments = path.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (segments.Length == 0) return null;

        for (int scopeIndex = scopes.Count - 1; scopeIndex >= 0; scopeIndex--)
        {
            if (!TryGetMember(scopes[scopeIndex], segments[0], out object? current)) continue;
            bool found = true;
            for (int i = 1; i < segments.Length; i++)
            {
                if (current is null || !TryGetMember(current, segments[i], out object? next))
                {
                    found = false;
                    break;
                }
                current = next;
            }
            if (found) return current;
        }
        return null;
    }

    private static bool TryGetMember(object source, string name, out object? value)
    {
        if (source is IReadOnlyDictionary<string, object?> readOnly && readOnly.TryGetValue(name, out value)) return true;
        if (source is IDictionary dictionary && dictionary.Contains(name))
        {
            value = dictionary[name];
            return true;
        }

        PropertyInfo? property = source.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        if (property is not null && property.GetIndexParameters().Length == 0)
        {
            value = property.GetValue(source);
            return true;
        }

        value = null;
        return false;
    }

    private static bool IsTruthy(object? value) => value switch
    {
        null => false,
        bool boolean => boolean,
        string text => !string.IsNullOrWhiteSpace(text),
        byte number => number != 0,
        short number => number != 0,
        int number => number != 0,
        long number => number != 0,
        _ => true
    };

    private abstract record Node;
    private sealed record TextNode(string Value) : Node;
    private sealed record ValueNode(string Path, bool Raw) : Node;
    private sealed record EachNode(string Path, List<Node> Children) : Node;
    private sealed record IfNode(string Path, List<Node> WhenTrue, List<Node> WhenFalse) : Node;
}
