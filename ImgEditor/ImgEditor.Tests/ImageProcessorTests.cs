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
            // 読み取り専用属性が残っていると削除できないため、先に解除する。
            foreach (var file in Directory.EnumerateFiles(_directory, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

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

    [Fact]
    public void Export_CanOverwriteTheFileItWasLoadedFrom()
    {
        var path = Path.Combine(_directory, "photo.png");
        using (var seed = new MagickImage(MagickColors.Red, 120, 80))
        {
            seed.Write(path);
        }

        // 実際の保存経路と同じく、読み込み中の MagickImage を保持したまま上書きする。
        using var loaded = new MagickImage(path);
        ImageProcessor.Export(loaded, new Int32Rect(0, 0, 120, 80), 60, 40, OutputFormat.Png, 90, path);

        using var result = new MagickImage(path);
        Assert.Equal(60u, result.Width);
        Assert.Equal(40u, result.Height);
    }

    [Fact]
    public void Export_OverwritesReadOnlyFile()
    {
        var path = Path.Combine(_directory, "readonly.png");
        using (var seed = new MagickImage(MagickColors.Green, 120, 80))
        {
            seed.Write(path);
        }

        File.SetAttributes(path, FileAttributes.ReadOnly);

        using var source = new MagickImage(MagickColors.Red, 120, 80);
        ImageProcessor.Export(source, new Int32Rect(0, 0, 120, 80), 60, 40, OutputFormat.Png, 90, path);

        using var result = new MagickImage(path);
        Assert.Equal(60u, result.Width);
        Assert.Equal(40u, result.Height);
    }
}
