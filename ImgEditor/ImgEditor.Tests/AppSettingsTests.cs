using ImgEditor.Models;
using ImgEditor.Services;

namespace ImgEditor.Tests;

public sealed class AppSettingsTests : IDisposable
{
    private readonly string _directory;

    public AppSettingsTests()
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
    public void Normalize_ClampsQualityAndKeepsFixedSizeConsistent()
    {
        var settings = new AppSettings
        {
            Ratio = new AspectRatio(16, 9),
            Output = new OutputSettings
            {
                Quality = 150,
                LongEdge = -1,
                Width = 1600,
                Height = 1,
            },
        };

        settings.Normalize();

        Assert.Equal(100, settings.Output.Quality);
        Assert.Equal(1600, settings.Output.LongEdge);
        Assert.Equal(1600, settings.Output.Width);
        Assert.Equal(900, settings.Output.Height);
    }

    [Fact]
    public void Normalize_ReplacesInvalidRatio()
    {
        var settings = new AppSettings
        {
            Ratio = new AspectRatio(0, 0),
        };

        settings.Normalize();

        Assert.True(settings.Ratio.IsValid);
        Assert.Equal(16d / 9d, settings.Ratio.Value, 10);
    }

    [Fact]
    public void SettingsService_RoundTripsJson()
    {
        var path = Path.Combine(_directory, "settings.json");
        var service = new SettingsService(path);
        var settings = new AppSettings
        {
            LastWorkingDirectory = @"C:\Pictures\BlogCrops",
            SaveDirectory = @"C:\Pictures\Out",
            Ratio = new AspectRatio(4, 3),
            Output = new OutputSettings
            {
                Mode = ResolutionMode.FixedSize,
                Width = 1200,
                Height = 900,
                Format = OutputFormat.Webp,
                Quality = 82,
            },
            AllowUpscale = true,
            ConfirmSaveDirectory = true,
        };

        service.Save(settings);
        var loaded = service.Load();

        Assert.Equal(settings.LastWorkingDirectory, loaded.LastWorkingDirectory);
        Assert.Equal(settings.SaveDirectory, loaded.SaveDirectory);
        Assert.Equal(4d / 3d, loaded.Ratio.Value, 10);
        Assert.Equal(ResolutionMode.FixedSize, loaded.Output.Mode);
        Assert.Equal(OutputFormat.Webp, loaded.Output.Format);
        Assert.Equal(82, loaded.Output.Quality);
        Assert.True(loaded.AllowUpscale);
        Assert.True(loaded.ConfirmSaveDirectory);
    }

    [Fact]
    public void SettingsService_ReturnsDefaultsForBrokenJson()
    {
        var path = Path.Combine(_directory, "settings.json");
        File.WriteAllText(path, "{ broken");

        var loaded = new SettingsService(path).Load();

        Assert.Equal(16d / 9d, loaded.Ratio.Value, 10);
        Assert.Equal(OutputFormat.Jpeg, loaded.Output.Format);
    }
}
