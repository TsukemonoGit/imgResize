using System.Windows;
using System.Windows.Media.Imaging;
using ImageMagick;
using ImageMagick.Drawing;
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

    [Fact]
    public void Load_AppliesClockwiseRotationToDimensionsAndPreview()
    {
        var path = CreateLeftRedRightBlueImage();

        using var loaded = ImageProcessor.Load(path, 90);

        Assert.Equal(1, loaded.Width);
        Assert.Equal(2, loaded.Height);

        // 時計回りに 90 度回転すると、左の赤が上・右の青が下へ移動する。
        var pixels = CopyPixels(loaded.Preview);
        Assert.True(IsRed(pixels, 0));
        Assert.True(IsBlue(pixels, 4));
    }

    [Fact]
    public void Rotate90_ClockwiseThenCounterClockwise_RestoresOrientation()
    {
        var path = CreateLeftRedRightBlueImage();
        using var loaded = ImageProcessor.Load(path);

        ImageProcessor.Rotate90(loaded, clockwise: true);

        Assert.Equal(1, loaded.Width);
        Assert.Equal(2, loaded.Height);
        var rotated = CopyPixels(loaded.Preview);
        Assert.True(IsRed(rotated, 0));
        Assert.True(IsBlue(rotated, 4));

        ImageProcessor.Rotate90(loaded, clockwise: false);

        Assert.Equal(2, loaded.Width);
        Assert.Equal(1, loaded.Height);
        var restored = CopyPixels(loaded.Preview);
        Assert.True(IsRed(restored, 0));
        Assert.True(IsBlue(restored, 4));
    }

    [Fact]
    public void Export_AfterRotation_WritesRotatedOrientation()
    {
        var path = CreateLeftRedRightBlueImage();
        using var loaded = ImageProcessor.Load(path, 90);
        var target = Path.Combine(_directory, "rotated.png");

        ImageProcessor.Export(
            loaded.Image,
            new Int32Rect(0, 0, loaded.Width, loaded.Height),
            1,
            2,
            OutputFormat.Png,
            90,
            target);

        using var result = ImageProcessor.Load(target);
        Assert.Equal(1, result.Width);
        Assert.Equal(2, result.Height);
        var pixels = CopyPixels(result.Preview);
        Assert.True(IsRed(pixels, 0));
        Assert.True(IsBlue(pixels, 4));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(90, 90)]
    [InlineData(180, 180)]
    [InlineData(270, 270)]
    [InlineData(-90, 270)]
    [InlineData(450, 90)]
    public void NormalizeRotation_RoundsToQuarterTurns(int input, int expected)
    {
        Assert.Equal(expected, ImageProcessor.NormalizeRotation(input));
    }

    private string CreateLeftRedRightBlueImage()
    {
        var path = Path.Combine(_directory, "rotate-source.png");
        using var image = new MagickImage(MagickColors.Red, 2, 1);
        new Drawables()
            .FillColor(MagickColors.Blue)
            .Rectangle(1, 0, 1, 0)
            .Draw(image);
        image.Write(path);
        return path;
    }

    private static byte[] CopyPixels(BitmapSource source)
    {
        var stride = source.PixelWidth * 4;
        var pixels = new byte[stride * source.PixelHeight];
        source.CopyPixels(pixels, stride, 0);
        return pixels;
    }

    private static bool IsRed(byte[] bgra, int offset) => bgra[offset + 2] > 200 && bgra[offset] < 50;

    private static bool IsBlue(byte[] bgra, int offset) => bgra[offset] > 200 && bgra[offset + 2] < 50;
}
