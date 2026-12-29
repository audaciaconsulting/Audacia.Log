using System.Text.Json.Nodes;

namespace Audacia.Log.AspNetCore.Tests.Redaction;

public class JsonRedactorTests
{
    /// <summary>
    /// Excluded properties are removed at any depth, case-insensitively and by partial name.
    /// </summary>
    [Test]
    public void Redact_RemovesExcludedPropertiesAtAnyDepth()
    {
        // Arrange
        var json = JsonNode.Parse("""{ "city": "Leeds", "nested": { "ApiSecret": "abc123", "items": [{ "secretCode": 1, "id": 2 }] } }""");

        // Act
        var redacted = JsonRedactor.Redact(json, 32, ["secret"]);

        // Assert
        Assert.That(redacted?.ToJsonString(), Is.EqualTo("""{"city":"Leeds","nested":{"items":[{"id":2}]}}"""));
    }

    /// <summary>
    /// Content beyond the maximum depth is dropped.
    /// </summary>
    [Test]
    public void Redact_DropsContentBeyondMaxDepth()
    {
        // Arrange
        var json = JsonNode.Parse("""{ "city": "Leeds", "nested": { "id": 1 } }""");

        // Act
        var redacted = JsonRedactor.Redact(json, 2, []);

        // Assert
        Assert.That(redacted?.ToJsonString(), Is.EqualTo("""{"city":"Leeds"}"""));
    }

    /// <summary>
    /// Nulls and objects left empty by redaction are omitted.
    /// </summary>
    [Test]
    public void Redact_OmitsNullsAndEmptyObjects()
    {
        // Arrange
        var json = JsonNode.Parse("""{ "name": null, "account": { "password": "x" } }""");

        // Act
        var redacted = JsonRedactor.Redact(json, 32, ["password"]);

        // Assert
        Assert.That(redacted, Is.Null);
    }
}
