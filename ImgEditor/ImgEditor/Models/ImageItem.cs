using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media.Imaging;

namespace ImgEditor.Models;

/// <summary>
/// ファイル一覧に表示する1画像分の状態。
/// フル解像度の画像本体は選択中の1枚だけを MainWindow が保持し、ここには表示用情報のみを持つ。
/// </summary>
public sealed class ImageItem : INotifyPropertyChanged
{
    private BitmapSource? _thumbnail;
    private int _originalWidth;
    private int _originalHeight;
    private bool _isDirty;
    private bool _thumbnailFailed;
    private DateTime? _lastSavedAt;

    public ImageItem(string filePath)
    {
        FilePath = filePath;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string FilePath { get; }

    public string FileName => Path.GetFileName(FilePath);

    public string BaseName => Path.GetFileNameWithoutExtension(FilePath);

    public ImageViewState ViewState { get; } = new();

    /// <summary>
    /// ディスク上の画像へ未保存の回転角度（0 / 90 / 180 / 270）。
    /// 画像を再選択したときの再適用と、上書き保存後の二重回転防止に使う。
    /// </summary>
    public int RotationDegrees { get; set; }

    public BitmapSource? Thumbnail
    {
        get => _thumbnail;
        set => SetField(ref _thumbnail, value);
    }

    public int OriginalWidth
    {
        get => _originalWidth;
        private set => SetField(ref _originalWidth, value);
    }

    public int OriginalHeight
    {
        get => _originalHeight;
        private set => SetField(ref _originalHeight, value);
    }

    public bool HasDimensions => OriginalWidth > 0 && OriginalHeight > 0;

    public bool IsDirty
    {
        get => _isDirty;
        set => SetField(ref _isDirty, value);
    }

    public bool ThumbnailFailed
    {
        get => _thumbnailFailed;
        set => SetField(ref _thumbnailFailed, value);
    }

    public DateTime? LastSavedAt
    {
        get => _lastSavedAt;
        set => SetField(ref _lastSavedAt, value);
    }

    /// <summary>サムネイル生成の多重起動を防ぐフラグ（UI スレッドのみで使用）。</summary>
    public bool ThumbnailLoading { get; set; }

    /// <summary>一覧に表示する現在のファイルサイズ。保存成功時に出力サイズへ更新する。</summary>
    public string DimensionText => HasDimensions ? $"{OriginalWidth}×{OriginalHeight}" : "—";

    public void SetDimensions(int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        OriginalWidth = width;
        OriginalHeight = height;
        OnPropertyChanged(nameof(HasDimensions));
        OnPropertyChanged(nameof(DimensionText));
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
