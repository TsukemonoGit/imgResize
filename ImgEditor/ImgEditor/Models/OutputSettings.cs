namespace ImgEditor.Models;

/// <summary>
/// 出力形式・品質・解像度の設定。
/// FixedSize ではアスペクト比を優先するため、幅を基準に高さを再計算する。
/// </summary>
public sealed class OutputSettings
{
    public ResolutionMode Mode { get; set; } = ResolutionMode.LongEdge;

    public int LongEdge { get; set; } = 1600;

    public int Width { get; set; } = 1600;

    public int Height { get; set; } = 900;

    public OutputFormat Format { get; set; } = OutputFormat.Jpeg;

    public int Quality { get; set; } = 90;

    public OutputSettings Clone() => new()
    {
        Mode = Mode,
        LongEdge = LongEdge,
        Width = Width,
        Height = Height,
        Format = Format,
        Quality = Quality,
    };

    /// <summary>
    /// 不正値を既定値へ寄せ、FixedSize の幅・高さを比率に一致させる。
    /// </summary>
    public void Normalize(AspectRatio ratio)
    {
        if (!ratio.IsValid)
        {
            ratio = new AspectRatio(16, 9);
        }

        LongEdge = LongEdge <= 0 ? 1600 : Math.Clamp(LongEdge, 1, 100_000);
        Quality = Math.Clamp(Quality, 0, 100);

        if (Width <= 0 && Height <= 0)
        {
            Width = 1600;
            Height = 900;
        }

        if (Width <= 0)
        {
            Width = Math.Max(1, Round(Height * ratio.Value));
        }

        Width = Math.Clamp(Width, 1, 100_000);
        Height = Math.Max(1, Round(Width / ratio.Value));
        Height = Math.Clamp(Height, 1, 100_000);
    }

    private static int Round(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
}
