using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ImageMagick;
using ImgEditor.Models;

namespace ImgEditor.Services;

public sealed record ThumbnailResult(BitmapSource Image, int OriginalWidth, int OriginalHeight);

/// <summary>
/// 選択中の画像1枚分。フル解像度の MagickImage と表示用プレビューを保持する。
/// </summary>
public sealed class LoadedImage : IDisposable
{
    public LoadedImage(MagickImage image, BitmapSource preview, BitmapSource thumbnail, int width, int height)
    {
        Image = image;
        Preview = preview;
        Thumbnail = thumbnail;
        Width = width;
        Height = height;
    }

    public MagickImage Image { get; }

    public BitmapSource Preview { get; private set; }

    public BitmapSource Thumbnail { get; private set; }

    public int Width { get; private set; }

    public int Height { get; private set; }

    /// <summary>
    /// 回転後のプレビュー・サムネイル・寸法へ差し替える。
    /// 画像本体と表示用ビットマップの向きを常に一致させるため、ImageProcessor からのみ呼ぶ。
    /// </summary>
    internal void UpdateVisuals(int width, int height, BitmapSource preview, BitmapSource thumbnail)
    {
        Width = width;
        Height = height;
        Preview = preview;
        Thumbnail = thumbnail;
    }

    public void Dispose() => Image.Dispose();
}

/// <summary>
/// Magick.NET を使った読み込み・サムネイル生成・書き出し。
/// WebP / EXIF Orientation / 透過を扱うため、WPF 標準デコーダーは使わない。
/// </summary>
public static class ImageProcessor
{
    private const int PreviewMaxEdge = 2560;
    private const int ThumbnailMaxEdge = 96;

    public static LoadedImage Load(string filePath, int rotationDegrees = 0)
    {
        var image = new MagickImage(filePath);
        try
        {
            PrepareForDisplay(image);
            ApplyRotation(image, rotationDegrees);

            var (previewBitmap, thumbnailBitmap, width, height) = BuildVisuals(image);
            return new LoadedImage(image, previewBitmap, thumbnailBitmap, width, height);
        }
        catch
        {
            image.Dispose();
            throw;
        }
    }

    public static ThumbnailResult? LoadThumbnail(string filePath, int rotationDegrees = 0)
    {
        try
        {
            using var image = new MagickImage(filePath);
            PrepareForDisplay(image);
            ApplyRotation(image, rotationDegrees);

            var width = checked((int)image.Width);
            var height = checked((int)image.Height);

            using var thumbnail = image.Clone();
            thumbnail.Resize(new MagickGeometry(ThumbnailMaxEdge, ThumbnailMaxEdge) { Greater = true });
            return new ThumbnailResult(ToBitmapSource(thumbnail), width, height);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 読み込み済み画像を 90 度回転し、プレビュー・サムネイル・寸法を作り直す。
    /// 画像本体を直接回転させることで、トリミング座標と書き出し結果の向きを一致させる。
    /// </summary>
    public static void Rotate90(LoadedImage loaded, bool clockwise)
    {
        // Magick.NET 15 では 90 度単位の回転も汎用 Rotate を使う。
        // 90 の倍数は補間なしで処理される。
        loaded.Image.Rotate(clockwise ? 90 : -90);
        loaded.Image.ResetPage();

        var (previewBitmap, thumbnailBitmap, width, height) = BuildVisuals(loaded.Image);
        loaded.UpdateVisuals(width, height, previewBitmap, thumbnailBitmap);
    }

    /// <summary>
    /// 回転角度を 0 / 90 / 180 / 270 のいずれかへ正規化する。
    /// 想定外の値は最寄りの 90 度単位へ丸め、表示と保存の向きを揃える。
    /// </summary>
    public static int NormalizeRotation(int degrees)
    {
        var normalized = ((degrees % 360) + 360) % 360;
        return (int)(Math.Round(normalized / 90d, MidpointRounding.AwayFromZero) * 90) % 360;
    }

    private static void ApplyRotation(IMagickImage<byte> image, int rotationDegrees)
    {
        switch (NormalizeRotation(rotationDegrees))
        {
            case 90:
                image.Rotate(90);
                image.ResetPage();
                break;
            case 180:
                image.Rotate(180);
                image.ResetPage();
                break;
            case 270:
                image.Rotate(-90);
                image.ResetPage();
                break;
        }
    }

    private static (BitmapSource Preview, BitmapSource Thumbnail, int Width, int Height) BuildVisuals(IMagickImage<byte> image)
    {
        var width = checked((int)image.Width);
        var height = checked((int)image.Height);

        using var preview = image.Clone();
        if (width > PreviewMaxEdge || height > PreviewMaxEdge)
        {
            preview.Resize(new MagickGeometry(PreviewMaxEdge, PreviewMaxEdge) { Greater = true });
        }

        var previewBitmap = ToBitmapSource(preview);

        using var thumbnail = preview.Clone();
        thumbnail.Resize(new MagickGeometry(ThumbnailMaxEdge, ThumbnailMaxEdge) { Greater = true });
        return (previewBitmap, ToBitmapSource(thumbnail), width, height);
    }

    /// <summary>
    /// 枠内を切り抜き、指定サイズへリサイズして保存する。
    /// 上書き時も元ファイルを壊さないよう、同一フォルダの一時ファイルへ書いてから置換する。
    /// </summary>
    public static void Export(
        MagickImage source,
        Int32Rect crop,
        int targetWidth,
        int targetHeight,
        OutputFormat format,
        int quality,
        string targetPath)
    {
        if (targetWidth <= 0 || targetHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(targetWidth), "出力サイズが不正です。");
        }

        var sourceWidth = checked((int)source.Width);
        var sourceHeight = checked((int)source.Height);

        var cropX = Math.Clamp(crop.X, 0, Math.Max(0, sourceWidth - 1));
        var cropY = Math.Clamp(crop.Y, 0, Math.Max(0, sourceHeight - 1));
        var cropWidth = Math.Clamp(crop.Width, 1, sourceWidth - cropX);
        var cropHeight = Math.Clamp(crop.Height, 1, sourceHeight - cropY);

        using var image = source.Clone();
        image.Crop(new MagickGeometry((uint)cropWidth, (uint)cropHeight)
        {
            X = cropX,
            Y = cropY,
            IgnoreAspectRatio = true,
        });
        image.ResetPage();

        image.FilterType = FilterType.Lanczos;
        image.Resize(new MagickGeometry((uint)targetWidth, (uint)targetHeight)
        {
            IgnoreAspectRatio = true,
        });

        if (format == OutputFormat.Jpeg)
        {
            // JPEG は透過を扱えないため白背景に合成する。
            image.BackgroundColor = MagickColors.White;
            image.Alpha(AlphaAction.Remove);
        }

        if (format is OutputFormat.Jpeg or OutputFormat.Webp)
        {
            image.Quality = (uint)Math.Clamp(quality, 0, 100);
        }

        // 位置情報などのメタデータを引き継がない。
        image.Strip();

        var fullPath = Path.GetFullPath(targetPath);
        var directory = Path.GetDirectoryName(fullPath) ?? throw new IOException("保存先フォルダを特定できませんでした。");
        Directory.CreateDirectory(directory);

        var temporaryPath = Path.Combine(
            directory,
            $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            image.Write(temporaryPath, ToMagickFormat(format));
            ReplaceFile(temporaryPath, fullPath);
        }
        finally
        {
            TryDelete(temporaryPath);
        }
    }

    /// <summary>
    /// 一時ファイルを保存先へ置換する。
    /// 読み取り専用属性が付いた既存ファイルは MoveFileEx で置換できず
    /// UnauthorizedAccessException になるため、属性を一時的に解除して再試行する。
    /// </summary>
    private static void ReplaceFile(string temporaryPath, string fullPath)
    {
        var hadReadOnly = false;
        var originalAttributes = default(FileAttributes);

        if (File.Exists(fullPath))
        {
            originalAttributes = File.GetAttributes(fullPath);
            hadReadOnly = (originalAttributes & FileAttributes.ReadOnly) != 0;
            if (hadReadOnly)
            {
                File.SetAttributes(fullPath, originalAttributes & ~FileAttributes.ReadOnly);
            }
        }

        try
        {
            File.Move(temporaryPath, fullPath, overwrite: true);
        }
        catch
        {
            // 置換に失敗した場合は、元の読み取り専用属性へ戻す。
            if (hadReadOnly)
            {
                TrySetAttributes(fullPath, originalAttributes);
            }

            throw;
        }

        // 保存は成功したが、元の保護状態を尊重して読み取り専用属性を復元する。
        if (hadReadOnly)
        {
            TrySetAttributes(fullPath, originalAttributes);
        }
    }

    private static void TrySetAttributes(string path, FileAttributes attributes)
    {
        try
        {
            if (File.Exists(path))
            {
                File.SetAttributes(path, attributes);
            }
        }
        catch
        {
            // 属性の復元失敗は保存自体の成否に影響させない。
        }
    }

    private static void PrepareForDisplay(IMagickImage<byte> image)
    {
        // EXIF Orientation をピクセルへ反映し、以降の座標計算を統一する。
        image.AutoOrient();

        try
        {
            // カラープロファイルを sRGB に統一する。プロファイルが無い場合は現状維持。
            image.TransformColorSpace(ColorProfiles.SRGB);
        }
        catch
        {
            // 変換できない画像はそのまま表示する。
        }
    }

    private static BitmapSource ToBitmapSource(IMagickImage<byte> image)
    {
        var width = checked((int)image.Width);
        var height = checked((int)image.Height);
        using var pixels = image.GetPixels();
        var data = pixels.ToByteArray(PixelMapping.BGRA);

        var bitmap = BitmapSource.Create(
            width,
            height,
            96,
            96,
            PixelFormats.Bgra32,
            null,
            data,
            width * 4);
        bitmap.Freeze();
        return bitmap;
    }

    private static MagickFormat ToMagickFormat(OutputFormat format) => format switch
    {
        OutputFormat.Jpeg => MagickFormat.Jpeg,
        OutputFormat.Png => MagickFormat.Png,
        OutputFormat.Webp => MagickFormat.WebP,
        _ => MagickFormat.Jpeg,
    };

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // 一時ファイルの削除失敗は無視する。
        }
    }
}
