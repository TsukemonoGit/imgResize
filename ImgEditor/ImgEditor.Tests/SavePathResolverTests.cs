using ImgEditor.Models;

namespace ImgEditor.Tests;

public sealed class SavePathResolverTests : IDisposable
{
    private readonly string _directory;

    public SavePathResolverTests()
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

    [Fact]
    public void ResolveOverwritePath_SameFormat_ReturnsSourcePath()
    {
        var source = Path.Combine(_directory, "photo.jpg");
        File.WriteAllBytes(source, Array.Empty<byte>());

        Assert.Equal(source, SavePathResolver.ResolveOverwritePath(source, OutputFormat.Jpeg));
    }

    [Fact]
    public void ResolveOverwritePath_DifferentFormat_CreatesNewExtension()
    {
        var source = Path.Combine(_directory, "photo.jpg");
        File.WriteAllBytes(source, Array.Empty<byte>());

        var target = SavePathResolver.ResolveOverwritePath(source, OutputFormat.Png);

        Assert.Equal(Path.Combine(_directory, "photo.png"), target);
        Assert.True(File.Exists(source));
    }

    [Fact]
    public void ResolveOverwritePath_ExistingTarget_AddsSequence()
    {
        var source = Path.Combine(_directory, "photo.jpg");
        var existing = Path.Combine(_directory, "photo.png");
        File.WriteAllBytes(source, Array.Empty<byte>());
        File.WriteAllBytes(existing, Array.Empty<byte>());

        var target = SavePathResolver.ResolveOverwritePath(source, OutputFormat.Png);

        Assert.Equal(Path.Combine(_directory, "photo_1.png"), target);
    }

    [Fact]
    public void GetDefaultSaveAsPath_UsesCropSuffixAndSequence()
    {
        var source = Path.Combine(_directory, "photo.jpg");
        File.WriteAllBytes(source, Array.Empty<byte>());
        File.WriteAllBytes(Path.Combine(_directory, "photo_crop.jpg"), Array.Empty<byte>());

        var target = SavePathResolver.GetDefaultSaveAsPath(_directory, source, OutputFormat.Jpeg);

        Assert.Equal(Path.Combine(_directory, "photo_crop_1.jpg"), target);
    }

    [Fact]
    public void EnsureUniquePath_ReturnsSamePathWhenMissing()
    {
        var path = Path.Combine(_directory, "missing.webp");
        Assert.Equal(path, SavePathResolver.EnsureUniquePath(path));
    }
}
