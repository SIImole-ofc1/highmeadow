namespace Highmeadow.Core.Tests;

public class UpdateTests
{
    const string Sample = """
    {
      "tag_name": "v1.0.12",
      "name": "Highmeadow 1.0.12",
      "body": "- Faster watering\n- Pebble wanders further\n",
      "assets": [
        { "name": "Highmeadow-1.0.12.dmg", "size": 40000000, "browser_download_url": "https://example.com/a.dmg" },
        { "name": "Highmeadow-mac-arm64.zip", "size": 39000000,
          "digest": "sha256:ABCDEF0123", "browser_download_url": "https://example.com/arm64.zip" }
      ]
    }
    """;

    [Fact]
    public void Parse_FindsTheVersionAndTheRightDownload()
    {
        var r = ReleaseFeed.Parse(Sample, "Highmeadow-mac-arm64.zip");
        Assert.NotNull(r);
        Assert.Equal(new Version(1, 0, 12), r.Version);
        Assert.Equal("https://example.com/arm64.zip", r.DownloadUrl);
        Assert.Equal(39000000, r.Size);
        Assert.Equal("abcdef0123", r.Sha256);
    }

    [Fact]
    public void Parse_HasNoDownloadWhenThisComputerIsntBuiltFor()
    {
        var r = ReleaseFeed.Parse(Sample, "Highmeadow-mac-x64.zip");
        Assert.NotNull(r);
        Assert.Null(r.DownloadUrl);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{\"message\": \"Not Found\"}")]
    [InlineData("{\"tag_name\": \"latest\"}")]
    [InlineData("[]")]
    public void Parse_ReturnsNullForAnswersItCantUse(string json) =>
        Assert.Null(ReleaseFeed.Parse(json, "Highmeadow-mac-arm64.zip"));

    [Theory]
    [InlineData("v1.0.12", 1, 0, 12)]
    [InlineData("1.0.3", 1, 0, 3)]
    [InlineData("1.0.3.0", 1, 0, 3)]
    [InlineData("1.2", 1, 2, 0)]
    [InlineData("v2.0.1+abc123", 2, 0, 1)]
    public void TryParseVersion_ReadsCommonForms(string text, int major, int minor, int build)
    {
        Assert.True(ReleaseFeed.TryParseVersion(text, out var v));
        Assert.Equal(new Version(major, minor, build), v);
    }

    [Fact]
    public void IsNewer_ComparesNumbersNotText()
    {
        Assert.True(ReleaseFeed.IsNewer(new Version(1, 0, 10), new Version(1, 0, 9)));
        Assert.False(ReleaseFeed.IsNewer(new Version(1, 0, 9), new Version(1, 0, 9, 0)));
        Assert.False(ReleaseFeed.IsNewer(new Version(1, 0, 8), new Version(1, 0, 9)));
    }

    [Fact]
    public void NoteLines_StripsListMarkers()
    {
        var lines = ReleaseFeed.NoteLines("## Changes\n- Faster watering\n\n* Pebble wanders further\n- Third\n", 2);
        Assert.Equal(new[] { "Faster watering", "Pebble wanders further" }, lines);
    }
}
