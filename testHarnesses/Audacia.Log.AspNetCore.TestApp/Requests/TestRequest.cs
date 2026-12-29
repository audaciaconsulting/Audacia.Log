namespace Audacia.Log.AspNetCore.TestApp.Requests;

/// <summary>
/// Request payload containing a mix of safe and redactable fields.
/// </summary>
public sealed class TestRequest
{
    /// <summary>
    /// Gets or sets a safe value.
    /// </summary>
    public string Notes { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a redactable value.
    /// </summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a redactable value.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a nested object.
    /// </summary>
    public TestAddress? Address { get; set; }
}
