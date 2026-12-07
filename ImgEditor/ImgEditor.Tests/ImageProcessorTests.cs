using System.Windows;
using ImageMagick;
using ImgEditor.Models;
using ImgEditor.Services;

namespace ImgEditor.Tests;

public sealed class ImageProcessorTests : IDisposable
{
    private readonly string _directory;

    public ImageProcessorTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "ImgEditorTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_directory, recursive: true);
        }
        catch
        {
            // テスト後の削除失敗は無視する。
        }
    }

    [Theory]
    [InlineData(OutputFormat.Jpeg, "jpg")]
    [InlineData(OutputFormat.Png, "png")]
    [InlineData(OutputFormat.Webp, "webp")]
    public void Export_WritesRequestedSizeAndLeavesSourceUntouched(OutputFormat format, string extension)
    {
        using var source = new MagickImage(MagickColors.Red, 400, 300);
        var target = Path.Combine(_directory, $"out.{extension}");

        ImageProcessor.Export(source, new Int32Rect(10, 20, 200, 100), 160, 80, format, 80, target);

        Assert.True(File.Exists(target));
        using var result = new MagickImage(target);
        Assert.Equal(160u, result.Width);
        Assert.Equal(80u, result.Height);
        Assert.Equal(400u, source.Width);
        Assert.Equal(300u, source.Height);
    }

    [Fact]
    public void Export_OverwritesExistingFileAtomically()
    {
        var target = Path.Combine(_directory, "overwrite.png");
        File.WriteAllText(target, "dummy");

        using var source = new MagickImage(MagickColors.Blue, 100, 100);
        ImageProcessor.Export(source, new Int32Rect(0, 0, 100, 100), 50, 50, OutputFormat.Png, 90, target);

        using var result = new MagickImage(target);
        Assert.Equal(50u, result.Width);
        Assert.Equal(50u, result.Height);
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
    }
}
