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

    [Theory]
    [InlineData(1.5d, "1.5:1")]
    [InlineData(0.75d, "0.75:1")]
    [InlineData(16d / 9d, "1.778:1")]
    public void FromValue_PreservesValueAndFormatsForDisplay(double value, string expected)
    {
        var ratio = AspectRatio.FromValue(value);

        Assert.Equal(value, ratio.Value, 10);
        Assert.Equal(expected, ratio.ToString());
    }

    [Fact]
    public void FromValue_UsesPresetEqualityForExactRatio()
    {
        Assert.True(AspectRatio.FromValue(16d / 9d).IsPreset);
        Assert.False(AspectRatio.FromValue(1.6d).IsPreset);
    }

    [Theory]
    [InlineData(0d)]
    [InlineData(-1d)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void FromValue_FallsBackToOneToOneForInvalidValue(double value)
    {
        var ratio = AspectRatio.FromValue(value);

        Assert.Equal(1d, ratio.Value);
        Assert.True(ratio.IsPreset);
    }
}
