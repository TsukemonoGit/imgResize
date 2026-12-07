using System.Text.Json.Serialization;

namespace ImgEditor.Models;

/// <summary>
/// %APPDATA%\ImgEditor\settings.json に永続化する設定。
/// </summary>
public sealed class AppSettings
{
    public string LastWorkingDirectory { get; set; } = string.Empty;

    public string SaveDirectory { get; set; } = string.Empty;

    [JsonPropertyName("aspectRatio")]
    public AspectRatio Ratio { get; set; } = new(16, 9);

    public OutputSettings Output { get; set; } = new();

    public bool AllowUpscale { get; set; }

    public bool ConfirmSaveDirectory { get; set; }

    public static AppSettings CreateDefault() => new();

    public AppSettings Clone() => new()
    {
        LastWorkingDirectory = LastWorkingDirectory,
        SaveDirectory = SaveDirectory,
        Ratio = Ratio.Clone(),
        Output = Output.Clone(),
        AllowUpscale = AllowUpscale,
        ConfirmSaveDirectory = ConfirmSaveDirectory,
    };

    /// <summary>読み込み直後に不正値を補正する。</summary>
    public void Normalize()
    {
        LastWorkingDirectory ??= string.Empty;
        SaveDirectory ??= string.Empty;
        Ratio ??= new AspectRatio(16, 9);
        if (!Ratio.IsValid)
        {
            Ratio = new AspectRatio(16, 9);
        }

        Output ??= new OutputSettings();
        Output.Normalize(Ratio);
    }
}
