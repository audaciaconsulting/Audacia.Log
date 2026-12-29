using System.Text.Json;

namespace Audacia.Log.AspNetCore.Tests.Redaction;

public class RedactionDictionaryTests
{
    /// <summary>
    /// Values containing quotes and backslashes are JSON-encoded, so they cannot add properties.
    /// </summary>
    [Test]
    public void ToString_EncodesValues()
    {
        // Arrange
        const string maliciousValue = "x\\\", \"injected\": \"y";
        var context = new Dictionary<string, object?> { ["notes"] = maliciousValue };

        // Act
        var json = new RedactionDictionary(context, 32, []).ToString();

        // Assert
        using var document = JsonDocument.Parse(json);
        using var enumerator = document.RootElement.EnumerateObject();
        var properties = enumerator.ToList();
        Assert.That(properties, Has.Count.EqualTo(1));
        Assert.That(properties[0].Value.GetString(), Is.EqualTo(maliciousValue));
    }

    /// <summary>
    /// Nested objects and lists produce valid JSON, with sensitive properties removed and values written as strings.
    /// </summary>
    [Test]
    public void ToString_WritesNestedObjectsAndLists()
    {
        // Arrange
        var context = new Dictionary<string, object?>
        {
            ["request"] = new { City = "Leeds", Password = "secret", Ids = new List<int> { 1, 2 } }
        };

        // Act
        var json = new RedactionDictionary(context, 32, ["password"]).ToString();

        // Assert
        Assert.That(json, Is.EqualTo("""{"request":{"City":"Leeds","Ids":["1","2"]}}"""));
    }
}
