namespace Audacia.Log.AspNetCore.TestApp.Requests;

/// <summary>
/// Nested payload object.
/// </summary>
public sealed class TestAddress
{
    /// <summary>
    /// Gets or sets a safe value.
    /// </summary>
    public string City { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a redactable value.
    /// </summary>
    public string PhoneNumber { get; set; } = string.Empty;
}
