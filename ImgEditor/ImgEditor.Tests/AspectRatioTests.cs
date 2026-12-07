using ImgEditor.Models;

namespace ImgEditor.Tests;

public class AspectRatioTests
{
    [Theory]
    [InlineData(16, 9, "16:9")]
    [InlineData(1, 1, "1:1")]
    [InlineData(1.5, 1, "1.5:1")]
    [InlineData(3, 2, "3:2")]
    public void ToString_FormatsWithoutUnnecessaryDecimals(double width, double height, string expected)
    {
        Assert.Equal(expected, new AspectRatio(width, height).ToString());
    }

    [Theory]
    [InlineData("16", "9", 16d / 9d)]
    [InlineData("1.5", "1", 1.5d)]
    public void TryParse_AcceptsPositiveNumbers(string width, string height, double expectedValue)
    {
        Assert.True(AspectRatio.TryParse(width, height, out var ratio));
        Assert.NotNull(ratio);
        Assert.Equal(expectedValue, ratio!.Value, 10);
    }

    [Theory]
    [InlineData("0", "9")]
    [InlineData("-1", "9")]
    [InlineData("abc", "9")]
    [InlineData("", "9")]
    public void TryParse_RejectsInvalidNumbers(string width, string height)
    {
        Assert.False(AspectRatio.TryParse(width, height, out _));
    }

    [Fact]
    public void PresetEquality_UsesRatioValue()
    {
        var ratio = new AspectRatio(32, 18);
        Assert.True(ratio.IsPreset);
        Assert.True(ratio.Equals(new AspectRatio(16, 9)));
    }

    [Fact]
    public void TryParse_AcceptsPresetText()
    {
        Assert.True(AspectRatio.TryParse("16:9", out var ratio));
        Assert.NotNull(ratio);
        Assert.Equal(16d / 9d, ratio!.Value, 10);
    }
}
