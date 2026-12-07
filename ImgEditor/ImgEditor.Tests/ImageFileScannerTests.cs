using ImgEditor.Services;

namespace ImgEditor.Tests;

public sealed class ImageFileScannerTests : IDisposable
{
    private readonly string _directory;

    public ImageFileScannerTests()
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
    public void Scan_ReturnsOnlySupportedFilesAtTopLevelSortedByName()
    {
        File.WriteAllText(Path.Combine(_directory, "b.png"), string.Empty);
        File.WriteAllText(Path.Combine(_directory, "a.jpg"), string.Empty);
        File.WriteAllText(Path.Combine(_directory, "c.webp"), string.Empty);
        File.WriteAllText(Path.Combine(_directory, "notes.txt"), string.Empty);

        var subDirectory = Path.Combine(_directory, "sub");
        Directory.CreateDirectory(subDirectory);
        File.WriteAllText(Path.Combine(subDirectory, "d.jpg"), string.Empty);

        var result = ImageFileScanner.Scan(_directory);

        Assert.Equal(
            new[] { "a.jpg", "b.png", "c.webp" },
            result.Select(Path.GetFileName).ToArray());
    }

    [Fact]
    public void Scan_MissingDirectory_ReturnsEmpty()
    {
        Assert.Empty(ImageFileScanner.Scan(Path.Combine(_directory, "missing")));
    }

    [Theory]
    [InlineData("photo.JPG", true)]
    [InlineData("photo.jpeg", true)]
    [InlineData("photo.PNG", true)]
    [InlineData("photo.webp", true)]
    [InlineData("photo.bmp", true)]
    [InlineData("photo.gif", true)]
    [InlineData("photo.tiff", false)]
    public void IsSupported_ChecksExtensionCaseInsensitively(string fileName, bool expected)
    {
        Assert.Equal(expected, ImageFileScanner.IsSupported(fileName));
    }
}
