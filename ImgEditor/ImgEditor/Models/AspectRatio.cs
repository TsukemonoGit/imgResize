using System.Globalization;

namespace ImgEditor.Models;

/// <summary>
/// トリミング枠のアスペクト比（W:H）。
/// プリセット比較は比率値で行うため、16:9 と 32:18 は同一として扱う。
/// </summary>
public sealed class AspectRatio : IEquatable<AspectRatio>
{
    private const double Epsilon = 1e-9;

    public double Width { get; set; } = 16;

    public double Height { get; set; } = 9;

    /// <summary>幅 / 高さ。無効な値の場合は 1 を返す。</summary>
    public double Value => IsValid ? Width / Height : 1d;

    public bool IsValid => IsFinitePositive(Width) && IsFinitePositive(Height);

    public AspectRatio()
    {
    }

    public AspectRatio(double width, double height)
    {
        Width = width;
        Height = height;
    }

    public static IReadOnlyList<AspectRatio> Presets { get; } = new[]
    {
        new AspectRatio(1, 1),
        new AspectRatio(4, 3),
        new AspectRatio(3, 2),
        new AspectRatio(16, 9),
    };

    public AspectRatio Clone() => new(Width, Height);

    /// <summary>
    /// 比率値（幅 / 高さ）から W:H を作る。四隅ドラッグの結果を設定へ反映するときに使う。
    /// 高さを 1 に固定することで、値の精度を保ったまま表示だけを丸める。
    /// </summary>
    public static AspectRatio FromValue(double value)
    {
        return IsFinitePositive(value)
            ? new AspectRatio(value, 1d)
            : new AspectRatio(1d, 1d);
    }

    public bool Equals(AspectRatio? other)
    {
        if (other is null || !IsValid || !other.IsValid)
        {
            return false;
        }

        return Math.Abs(Value - other.Value) <= Epsilon;
    }

    public override bool Equals(object? obj) => Equals(obj as AspectRatio);

    public override int GetHashCode() => Value.GetHashCode();

    /// <summary>プリセット（1:1 / 4:3 / 3:2 / 16:9）と一致するか。</summary>
    public bool IsPreset => Presets.Any(p => p.Equals(this));

    public override string ToString() => $"{Format(Width)}:{Format(Height)}";

    /// <summary>W:H 形式の文字列を解析する。0 以下の値や数値以外は失敗する。</summary>
    public static bool TryParse(string? widthText, string? heightText, out AspectRatio? ratio)
    {
        ratio = null;
        if (!TryParsePositive(widthText, out var width) || !TryParsePositive(heightText, out var height))
        {
            return false;
        }

        ratio = new AspectRatio(width, height);
        return true;
    }

    /// <summary>"16:9" のようなプリセット文字列を解析する。</summary>
    public static bool TryParse(string? text, out AspectRatio? ratio)
    {
        ratio = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var parts = text.Split(':', StringSplitOptions.TrimEntries);
        return parts.Length == 2 && TryParse(parts[0], parts[1], out ratio);
    }

    public static bool TryParsePositive(string? text, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        // 日本語環境でも "." を小数点として受け付けるため、CurrentCulture を優先しつつ Invariant も許容する。
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value) &&
            !double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
        {
            return false;
        }

        return IsFinitePositive(value);
    }

    /// <summary>
    /// 正の整数を解析する。ピクセル値用。
    /// double 版とオーバーロードすると out var が曖昧になるため、名前を分けている。
    /// </summary>
    public static bool TryParsePositiveInt(string? text, out int value)
    {
        value = 0;
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out value) || value <= 0)
        {
            return false;
        }

        return true;
    }

    private static bool IsFinitePositive(double value) => double.IsFinite(value) && value > 0;

    private static string Format(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
}
