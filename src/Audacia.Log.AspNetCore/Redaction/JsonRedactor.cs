using System.Collections.Generic;
using System.Text.Json.Nodes;
using Audacia.Log.AspNetCore.Extensions;

namespace Audacia.Log.AspNetCore.Redaction;

/// <summary>
/// Redacts JSON using the same rules as <see cref="RedactionDictionary"/>: excluded and null properties are removed,
/// content beyond the maximum depth is dropped, and empty objects and arrays are omitted.
/// </summary>
internal static class JsonRedactor
{
    /// <summary>
    /// Returns a redacted copy of <paramref name="node"/>, or <see langword="null"/> if nothing remains.
    /// </summary>
    /// <param name="node">JSON to redact.</param>
    /// <param name="maxDepth">Max depth to include.</param>
    /// <param name="excludedProperties">Property names, or parts of names, to remove.</param>
    /// <returns>The redacted JSON.</returns>
    public static JsonNode? Redact(JsonNode? node, int maxDepth, ICollection<string> excludedProperties)
    {
        return RedactNode(node, 0, maxDepth, excludedProperties);
    }

    private static JsonNode? RedactNode(JsonNode? node, int depth, int maxDepth, ICollection<string> excludedProperties)
    {
        if (node == null || depth >= maxDepth)
        {
            return null;
        }

        return node switch
        {
            JsonObject jsonObject => RedactObject(jsonObject, depth, maxDepth, excludedProperties),
            JsonArray jsonArray => RedactArray(jsonArray, depth, maxDepth, excludedProperties),
            _ => node.DeepClone()
        };
    }

    private static JsonObject? RedactObject(JsonObject jsonObject, int depth, int maxDepth, ICollection<string> excludedProperties)
    {
        var redacted = new JsonObject();
        foreach (var (name, value) in jsonObject)
        {
            if (name.ContainsStringCaseInsensitive(excludedProperties))
            {
                continue;
            }

            var redactedValue = RedactNode(value, depth + 1, maxDepth, excludedProperties);
            if (redactedValue != null)
            {
                redacted[name] = redactedValue;
            }
        }

        return redacted.Count > 0 ? redacted : null;
    }

    private static JsonArray? RedactArray(JsonArray jsonArray, int depth, int maxDepth, ICollection<string> excludedProperties)
    {
        var redacted = new JsonArray();
        foreach (var item in jsonArray)
        {
            var redactedItem = RedactNode(item, depth + 1, maxDepth, excludedProperties);
            if (redactedItem != null)
            {
                redacted.Add(redactedItem);
            }
        }

        return redacted.Count > 0 ? redacted : null;
    }
}
