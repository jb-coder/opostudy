using OpoStudy.Mobile.Core.Updates;

using Shouldly;

namespace OpoStudy.Mobile.Core.Tests.Updates;

public sealed class AppVersionPolicyTests
{
    [Theory]
    [InlineData("0.8.9", "0.9.0", "1.0.0", UpdateRequirement.Required)]
    [InlineData("0.9.0", "0.9.0", "1.0.0", UpdateRequirement.Recommended)]
    [InlineData("0.9.5", "0.9.0", "1.0.0", UpdateRequirement.Recommended)]
    [InlineData("1.0.0", "0.9.0", "1.0.0", UpdateRequirement.None)]
    [InlineData("1.2.0", "0.9.0", "1.0.0", UpdateRequirement.None)]
    [InlineData("0.9.0-rc.1", "0.9.0", "0.9.0", UpdateRequirement.None)]
    [InlineData("0.9.0+45", "0.9.0", "0.9.0", UpdateRequirement.None)]
    [InlineData("1.2", "1.2.0", "1.2.0", UpdateRequirement.None)]
    [InlineData("1.1", "1.2", "1.2", UpdateRequirement.Required)]
    [InlineData("1", "1.0.1", "1.0.1", UpdateRequirement.Required)]
    public void Evaluate_ComparesVersions_ReturnsExpectedRequirement(string current, string minimum, string latest, UpdateRequirement expected)
    {
        AppVersionPolicy.Evaluate(current, minimum, latest).ShouldBe(expected);
    }

    [Theory]
    [InlineData("abc", "0.9.0", "1.0.0")]
    [InlineData("0.1.0", "x.y", "1.0.0")]
    [InlineData("0.1.0", "0.9.0", "")]
    [InlineData("0.1.0", null, "1.0.0")]
    [InlineData("1.2.3.4", "0.9.0", "1.0.0")]
    [InlineData("-1.0.0", "0.9.0", "1.0.0")]
    public void Evaluate_UnparseableValue_ReturnsNone(string? current, string? minimum, string? latest)
    {
        AppVersionPolicy.Evaluate(current, minimum, latest).ShouldBe(UpdateRequirement.None);
    }
}
