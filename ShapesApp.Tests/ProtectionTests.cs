using ShapesApp.Shapes;
using Xunit;

namespace ShapesApp.Tests;

public class ProtectionTests
{
    [Fact]
    public void V1IsTheApiKeyOnly()
    {
        var level = Protection.Of("/v1/shapes", null);
        Assert.True(level.ApiKey);
        Assert.False(level.Approov);
        Assert.False(level.Signature);
        Assert.Equal("API key only. Anyone who copies the key can call the API.", level.Sentence);
        Assert.Equal("Protection: API key on, Approov off, Signature off", level.SpokenLabel("/v1/shapes"));
    }

    [Fact]
    public void V3AddsApproov()
    {
        var level = Protection.Of("/v3/shapes", "valid");
        Assert.True(level.Approov);
        Assert.False(level.Signature);
        Assert.Equal("Only the genuine app on a safe device gets a shape.", level.Sentence);
    }

    [Theory]
    [InlineData(null, false, "The API also checks request signatures when message signing is on.")]
    [InlineData("valid", true, "Each request is also signed by this app install.")]
    [InlineData("not_required", false, "Message signing is off for this app, so its requests are not signed.")]
    [InlineData("invalid", false, "The API also checks request signatures when message signing is on.")]
    public void V5ShowsASignatureOnlyAfterTheApiCheckedIt(string? install, bool signature, string sentence)
    {
        var level = Protection.Of("/v5/shapes", install);
        Assert.True(level.ApiKey);
        Assert.True(level.Approov);
        Assert.Equal(signature, level.Signature);
        Assert.Equal(sentence, level.Sentence);
    }

    [Fact]
    public void OtherPathsHideTheTrack()
    {
        var level = Protection.Of("/v2/shapes", null);
        Assert.False(level.IsKnown);
        Assert.Null(level.Sentence);
        Assert.Equal("Protection: GET /v2/shapes", level.SpokenLabel("/v2/shapes"));
    }

    [Fact]
    public void TheTrailingSlashOfTheTutorialUrlIsIgnored()
    {
        Assert.True(Protection.Of(Outcome.PathOf("https://shapes.approov.io/v3/shapes/"), null).Approov);
    }
}
