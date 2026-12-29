namespace Audacia.Log.AspNetCore.Tests.Attributes;

public class LogFilterAttributeTests
{
    /// <summary>
    /// Array properties use types allowed as attribute arguments.
    /// </summary>
    [Test]
    public void LogFilterAttribute_ExcludeArgumentsAndIncludeClaims_MustBeValidAttributeParameterType()
    {
        // Arrange
        var attributeType = typeof(LogFilterAttribute);

        Type[] validAttributeParameterTypes =
        [
            typeof(string),
            typeof(int),
            typeof(double),
            typeof(bool),
            typeof(Enum),
            typeof(string[])
        ];

        // Act
        var excludeArgumentsProperty = attributeType.GetProperty(nameof(LogFilterAttribute.ExcludeArguments));
        var includeClaimsProperty = attributeType.GetProperty(nameof(LogFilterAttribute.IncludeClaims));

        // Assert
        Assert.That(excludeArgumentsProperty, Is.Not.Null);
        Assert.That(includeClaimsProperty, Is.Not.Null);

        Assert.That(
            excludeArgumentsProperty.PropertyType,
            Is.AnyOf(validAttributeParameterTypes),
            "ExcludeArguments must be a valid attribute parameter type.");

        Assert.That(
            includeClaimsProperty.PropertyType,
            Is.AnyOf(validAttributeParameterTypes),
            "IncludeClaims must be a valid attribute parameter type.");
    }
}
