namespace ImgEditor.Services;

/// <summary>
/// 作業フォルダ直下のみを走査し、対応拡張子をファイル名昇順で返す。
/// </summary>
public static class ImageFileScanner
{
    public static readonly string[] SupportedExtensions =
    {
        ".jpg", ".jpeg", ".png", ".webp", ".bmp", ".gif",
    };

    public static IReadOnlyList<string> Scan(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
        {
            return Array.Empty<string>();
        }

        try
        {
            return Directory.EnumerateFiles(directory, "*", SearchOption.TopDirectoryOnly)
                .Where(IsSupported)
                .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (IOException)
        {
            return Array.Empty<string>();
        }
        catch (UnauthorizedAccessException)
        {
            return Array.Empty<string>();
        }
    }

    public static bool IsSupported(string filePath)
    {
        var extension = Path.GetExtension(filePath);
        return SupportedExtensions.Any(e => e.Equals(extension, StringComparison.OrdinalIgnoreCase));
    }
}
