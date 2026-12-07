namespace ImgEditor.Models;

/// <summary>
/// 画像ごとの位置・ズーム。アプリ起動中のみ保持する。
/// CenterX / CenterY は画像内の正規化座標（0〜1）で、枠の中心に表示する点を表す。
/// </summary>
public sealed class ImageViewState
{
    public double Zoom { get; set; } = 1d;

    public double CenterX { get; set; } = 0.5d;

    public double CenterY { get; set; } = 0.5d;

    public void Reset()
    {
        Zoom = 1d;
        CenterX = 0.5d;
        CenterY = 0.5d;
    }
}
