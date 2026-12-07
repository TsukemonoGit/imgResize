using ImgEditor.Models;

namespace ImgEditor.Tests;

public class OutputSizeCalculatorTests
{
    private static OutputSettings LongEdge(int value) => new()
    {
        Mode = ResolutionMode.LongEdge,
        LongEdge = value,
    };

    [Fact]
    public void LongEdge_Landscape_UsesLongEdgeForWidth()
    {
        var result = OutputSizeCalculator.Calculate(
            LongEdge(1600), new AspectRatio(16, 9), 4000, 3000, allowUpscale: true);

        Assert.Equal(1600, result.Width);
        Assert.Equal(900, result.Height);
        Assert.False(result.UpscaleLimited);
    }

    [Fact]
    public void LongEdge_Portrait_UsesLongEdgeForHeight()
    {
        var result = OutputSizeCalculator.Calculate(
            LongEdge(1600), new AspectRatio(9, 16), 3000, 4000, allowUpscale: true);

        Assert.Equal(900, result.Width);
        Assert.Equal(1600, result.Height);
    }

    [Fact]
    public void LongEdge_RoundsToNearestPixel()
    {
        var result = OutputSizeCalculator.Calculate(
            LongEdge(1000), new AspectRatio(3, 2), 3000, 2000, allowUpscale: true);

        Assert.Equal(1000, result.Width);
        Assert.Equal(667, result.Height);
    }

    [Fact]
    public void FixedSize_UsesWidthAndDerivesHeightFromRatio()
    {
        var settings = new OutputSettings
        {
            Mode = ResolutionMode.FixedSize,
            Width = 1600,
            Height = 900,
        };

        var result = OutputSizeCalculator.Calculate(
            settings, new AspectRatio(16, 9), 4000, 3000, allowUpscale: true);

        Assert.Equal(1600, result.Width);
        Assert.Equal(900, result.Height);
    }

    [Fact]
    public void WithoutUpscale_CapsAtCropSizeAndReportsLimited()
    {
        var result = OutputSizeCalculator.Calculate(
            LongEdge(1600), new AspectRatio(16, 9), 800, 450, allowUpscale: false);

        Assert.Equal(800, result.Width);
        Assert.Equal(450, result.Height);
        Assert.True(result.UpscaleLimited);
    }

    [Fact]
    public void WithUpscale_AllowsLargerThanCrop()
    {
        var result = OutputSizeCalculator.Calculate(
            LongEdge(1600), new AspectRatio(16, 9), 800, 450, allowUpscale: true);

        Assert.Equal(1600, result.Width);
        Assert.Equal(900, result.Height);
        Assert.False(result.UpscaleLimited);
    }

    [Fact]
    public void InvalidCrop_ReturnsEmpty()
    {
        var result = OutputSizeCalculator.Calculate(
            LongEdge(1600), new AspectRatio(16, 9), 0, 450, allowUpscale: true);

        Assert.Equal(0, result.Width);
        Assert.Equal(0, result.Height);
    }
}
