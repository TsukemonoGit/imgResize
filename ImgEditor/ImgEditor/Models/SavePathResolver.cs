namespace ImgEditor.Models;

/// <summary>
/// 保存先パスの決定規則。
/// 同じ形式なら上書き、異なる形式なら元ファイルを残して別名を作成する。
/// </summary>
public static class SavePathResolver
{
    public static string GetExtension(OutputFormat format) => format switch
    {
        OutputFormat.Jpeg => ".jpg",
        OutputFormat.Png => ".png",
        OutputFormat.Webp => ".webp",
        _ => ".jpg",
    };

    public static bool IsSameFormat(string sourcePath, OutputFormat format)
    {
        var extension = Path.GetExtension(sourcePath);
        return format switch
        {
            OutputFormat.Jpeg => extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
                                 || extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase),
            OutputFormat.Png => extension.Equals(".png", StringComparison.OrdinalIgnoreCase),
            OutputFormat.Webp => extension.Equals(".webp", StringComparison.OrdinalIgnoreCase),
            _ => false,
        };
    }

    /// <summary>
    /// 上書き保存時の出力先。形式が同じなら元ファイル、異なるなら別名（衝突時は連番）。
    /// </summary>
    public static string ResolveOverwritePath(string sourcePath, OutputFormat format)
    {
        if (IsSameFormat(sourcePath, format))
        {
            return sourcePath;
        }

        var directory = Path.GetDirectoryName(sourcePath) ?? string.Empty;
        var baseName = Path.GetFileNameWithoutExtension(sourcePath);
        var candidate = Path.Combine(directory, baseName + GetExtension(format));
        return EnsureUniquePath(candidate);
    }

    /// <summary>
    /// 「名前を付けて保存」の既定パス（&lt;元のベース名&gt;_crop.&lt;拡張子&gt;）。
    /// </summary>
    public static string GetDefaultSaveAsPath(string directory, string sourcePath, OutputFormat format)
    {
        var baseName = Path.GetFileNameWithoutExtension(sourcePath);
        var candidate = Path.Combine(directory, baseName + "_crop" + GetExtension(format));
        return EnsureUniquePath(candidate);
    }

    /// <summary>既存ファイルと衝突する場合は _1, _2 … を付与する。</summary>
    public static string EnsureUniquePath(string path)
    {
        if (!File.Exists(path))
        {
            return path;
        }

        var directory = Path.GetDirectoryName(path) ?? string.Empty;
        var baseName = Path.GetFileNameWithoutExtension(path);
        var extension = Path.GetExtension(path);

        for (var index = 1; index < 100_000; index++)
        {
            var candidate = Path.Combine(directory, $"{baseName}_{index}{extension}");
            if (!File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new IOException("連番の保存先を決定できませんでした。");
    }
}
