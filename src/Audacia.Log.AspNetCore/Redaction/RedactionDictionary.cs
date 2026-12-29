using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Audacia.CodeAnalysis.Analyzers.Helpers.MethodLength;
using Audacia.CodeAnalysis.Analyzers.Helpers.ParameterCount;
using Audacia.Log.AspNetCore.Extensions;

namespace Audacia.Log.AspNetCore.Redaction;

/// <summary>
/// Creates a dictionary of key value pairs, excluding parameters marked as personal information.
/// </summary>
internal sealed class RedactionDictionary : Dictionary<string, object>
{
    private ICollection<string> ExcludedProperties { get; }

    private int MaxDepth { get; }

    /// <summary>
    /// Creates a dictionary of key value pairs, excluding parameters marked as personal information.
    /// </summary>
    /// <param name="context">Dictionary of all arguments on the action context.</param>
    /// <param name="maxDepth">Max object depth to inspect before stopping.</param>
    /// <param name="excludedProperties">Parameter names where content should be redacted.</param>
    /// <exception cref="ArgumentNullException">Thrown when excluded properties has a value of null.</exception>
    public RedactionDictionary(
        IDictionary<string, object?> context,
        int maxDepth,
        ICollection<string> excludedProperties)
    {
        if (context == null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        if (maxDepth < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxDepth), maxDepth, "MaxDepth must be zero or above");
        }

        MaxDepth = maxDepth;
        ExcludedProperties = excludedProperties ?? throw new ArgumentNullException(nameof(excludedProperties));

        foreach (var argument in context)
        {
            IncludeData(argument.Key, argument.Value, 0, this);
        }
    }

    /// <summary>
    /// Converts dictionary content to a JSON object string, writing values as strings.
    /// </summary>
    /// <returns>Returns dictionary content as a JSON object string.</returns>
    public override string ToString()
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            WriteValue(writer, this);
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    [MaxMethodLength(13, Justification = "Method is concise and splitting out would not improve readability.")]
    private void IncludeData(
        string name,
        object? data,
        int depth,
        IDictionary<string, object> parent)
    {
        // Skip logging of null data
        // Redact when parameter names contain excluded words
        if (depth >= MaxDepth || data == null || name.ContainsStringCaseInsensitive(ExcludedProperties))
        {
            return;
        }

        var type = data.GetType();

        // Filter insecure keys from dictionaries
        if (type.IsDictionary())
        {
            IncludeDictionary(name, (data as IEnumerable)!, depth, parent);
            return;
        }

        // Filter insecure objects from lists
        if (type.IsList())
        {
            IncludeList(name, (data as IEnumerable)!, depth, parent);
            return;
        }

        // Filter insecure nested parameters from classes / structs
        if (type.IsClassObject() || type.IsNonDisplayableStruct(data))
        {
            IncludeObject(
                name,
                data,
                depth,
                parent);
            return;
        }

        // Include parameter name and value on the parent object's dictionary
        parent.Add(name, data);
    }

    private void IncludeDictionary(
        string name,
        IEnumerable data,
        int depth,
        IDictionary<string, object> parent)
    {
        var objectData = new Dictionary<string, object>();
        foreach (var entry in data)
        {
            var key = entry.GetDictionaryKey();
            var value = entry.GetDictionaryValue();
            IncludeData(key, value, depth + 1, objectData);
        }

        // Append data to the parent object's dictionary
        if (objectData.Count > 0)
        {
            parent.Add(name, objectData);
        }
    }

    private void IncludeList(
        string name,
        IEnumerable data,
        int depth,
        IDictionary<string, object> parent)
    {
        var objectData = new Dictionary<string, object>();

        var index = 0;
        var enumerator = data.GetEnumerator();
        while (enumerator.MoveNext())
        {
            IncludeData($"{index}", enumerator.Current, depth + 1, objectData);
            index++;
        }

        // Append data to the parent object's dictionary
        if (objectData.Count > 0)
        {
            parent.Add(name, objectData.Values);
        }
    }

    [MaxParameterCount(5, Justification = "Method is concise and splitting out would not improve readability.")]
    private void IncludeObject(
        string name,
        object data,
        int depth,
        IDictionary<string, object> parent)
    {
        var objectData = new Dictionary<string, object>();
        var type = data.GetType();

        // Append safe fields to objectData
        foreach (var fieldInfo in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            IncludeData(fieldInfo.Name, fieldInfo.GetValue(data), depth + 1, objectData);
        }

        // Append safe properties to objectData
        foreach (var propertyInfo in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            IncludeData(propertyInfo.Name, propertyInfo.GetValue(data), depth + 1, objectData);
        }

        // Append objectData to the parent object's dictionary
        if (objectData.Count > 0)
        {
            parent.Add(name, objectData);
        }
    }

    private static void WriteValue(Utf8JsonWriter writer, object value)
    {
        switch (value)
        {
            case Dictionary<string, object> dictionary:
                WriteObject(writer, dictionary);
                break;
            case ValueCollection list:
                WriteArray(writer, list);
                break;
            default:
                writer.WriteStringValue(value.ToString());
                break;
        }
    }

    private static void WriteObject(Utf8JsonWriter writer, Dictionary<string, object> dictionary)
    {
        writer.WriteStartObject();
        foreach (var (key, item) in dictionary)
        {
            writer.WritePropertyName(key);
            WriteValue(writer, item);
        }

        writer.WriteEndObject();
    }

    private static void WriteArray(Utf8JsonWriter writer, ValueCollection list)
    {
        writer.WriteStartArray();
        foreach (var item in list)
        {
            WriteValue(writer, item);
        }

        writer.WriteEndArray();
    }
}
