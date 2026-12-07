namespace ImgEditor.Models;

/// <summary>
/// トリミング後の実ピクセル数と出力設定から、最終的な出力サイズを決める。
/// アスペクト比を常に優先し、四捨五入で端数を処理する。
/// </summary>
public static class OutputSizeCalculator
{
    public static OutputSize Calculate(
        OutputSettings output,
        AspectRatio ratio,
        int cropWidth,
        int cropHeight,
        bool allowUpscale)
    {
        if (!ratio.IsValid || cropWidth <= 0 || cropHeight <= 0)
        {
            return new OutputSize(0, 0, false);
        }

        int targetWidth;
        int targetHeight;

        if (output.Mode == ResolutionMode.LongEdge)
        {
            var longEdge = Math.Max(1, output.LongEdge);
            if (ratio.Value >= 1d)
            {
                targetWidth = longEdge;
                targetHeight = Math.Max(1, Round(longEdge / ratio.Value));
            }
            else
            {
                targetHeight = longEdge;
                targetWidth = Math.Max(1, Round(longEdge * ratio.Value));
            }
        }
        else
        {
            // 幅を基準に高さを比率から求める。幅が未指定なら高さを基準にする。
            var width = output.Width > 0
                ? output.Width
                : Math.Max(1, Round(output.Height * ratio.Value));
            targetWidth = Math.Max(1, width);
            targetHeight = Math.Max(1, Round(targetWidth / ratio.Value));
        }

        var limited = false;
        if (!allowUpscale && (targetWidth > cropWidth || targetHeight > cropHeight))
        {
            // 元画像（トリミング後）を超えない範囲で縮小する。
            var scale = Math.Min(1d, Math.Min((double)cropWidth / targetWidth, (double)cropHeight / targetHeight));
            targetWidth = Math.Max(1, Round(targetWidth * scale));
            targetHeight = Math.Max(1, Round(targetHeight * scale));
            targetWidth = Math.Min(targetWidth, cropWidth);
            targetHeight = Math.Min(targetHeight, cropHeight);
            limited = true;
        }

        return new OutputSize(targetWidth, targetHeight, limited);
    }

    private static int Round(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
}
