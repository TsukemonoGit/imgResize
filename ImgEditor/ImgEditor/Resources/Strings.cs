using System.Globalization;
using System.Resources;

namespace ImgEditor.Resources;

/// <summary>
/// .resx の文言を参照するための薄いラッパー。
/// 英語UIを追加する際は Strings.en.resx を追加するだけで切り替えられる。
/// </summary>
public static class Strings
{
    private static readonly ResourceManager ResourceManager =
        new("ImgEditor.Resources.Strings", typeof(Strings).Assembly);

    private static string Get(string key)
        => ResourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;

    public static string AppName => Get(nameof(AppName));
    public static string WindowTitleEmpty => Get(nameof(WindowTitleEmpty));
    public static string WindowTitle => Get(nameof(WindowTitle));
    public static string MenuFile => Get(nameof(MenuFile));
    public static string MenuEdit => Get(nameof(MenuEdit));
    public static string MenuSettings => Get(nameof(MenuSettings));
    public static string MenuHelp => Get(nameof(MenuHelp));
    public static string MenuOpenFolder => Get(nameof(MenuOpenFolder));
    public static string MenuSave => Get(nameof(MenuSave));
    public static string MenuSaveAs => Get(nameof(MenuSaveAs));
    public static string MenuExit => Get(nameof(MenuExit));
    public static string MenuResetView => Get(nameof(MenuResetView));
    public static string MenuRotateLeft => Get(nameof(MenuRotateLeft));
    public static string MenuRotateRight => Get(nameof(MenuRotateRight));
    public static string MenuChangeRatio => Get(nameof(MenuChangeRatio));
    public static string MenuCustomRatio => Get(nameof(MenuCustomRatio));
    public static string MenuSettingsDialog => Get(nameof(MenuSettingsDialog));
    public static string MenuAbout => Get(nameof(MenuAbout));
    public static string ToolbarOpenFolder => Get(nameof(ToolbarOpenFolder));
    public static string ToolbarRatio => Get(nameof(ToolbarRatio));
    public static string ToolbarFormat => Get(nameof(ToolbarFormat));
    public static string ToolbarResolution => Get(nameof(ToolbarResolution));
    public static string ToolbarRotate => Get(nameof(ToolbarRotate));
    public static string RotateLeftTip => Get(nameof(RotateLeftTip));
    public static string RotateRightTip => Get(nameof(RotateRightTip));
    public static string ToolbarSave => Get(nameof(ToolbarSave));
    public static string ToolbarSaveAs => Get(nameof(ToolbarSaveAs));
    public static string ToolbarCustom => Get(nameof(ToolbarCustom));
    public static string LongEdge => Get(nameof(LongEdge));
    public static string FixedSize => Get(nameof(FixedSize));
    public static string Px => Get(nameof(Px));
    public static string TimesSymbol => Get(nameof(TimesSymbol));
    public static string EmptyPrompt => Get(nameof(EmptyPrompt));
    public static string EmptyPromptButton => Get(nameof(EmptyPromptButton));
    public static string FileListHeaderFormat => Get(nameof(FileListHeaderFormat));
    public static string NoImages => Get(nameof(NoImages));
    public static string Loading => Get(nameof(Loading));
    public static string LoadingFileFormat => Get(nameof(LoadingFileFormat));
    public static string Saving => Get(nameof(Saving));
    public static string SavingFileFormat => Get(nameof(SavingFileFormat));
    public static string Ready => Get(nameof(Ready));
    public static string FolderNotSelected => Get(nameof(FolderNotSelected));
    public static string Unedited => Get(nameof(Unedited));
    public static string Editing => Get(nameof(Editing));
    public static string Edited => Get(nameof(Edited));
    public static string ZoomFormat => Get(nameof(ZoomFormat));
    public static string LastSavedFormat => Get(nameof(LastSavedFormat));
    public static string SettingsTitle => Get(nameof(SettingsTitle));
    public static string OutputFormat => Get(nameof(OutputFormat));
    public static string Quality => Get(nameof(Quality));
    public static string OutputResolution => Get(nameof(OutputResolution));
    public static string AspectRatioLabel => Get(nameof(AspectRatioLabel));
    public static string Custom => Get(nameof(Custom));
    public static string AllowUpscale => Get(nameof(AllowUpscale));
    public static string ConfirmSaveDirectory => Get(nameof(ConfirmSaveDirectory));
    public static string SaveDirectoryLabel => Get(nameof(SaveDirectoryLabel));
    public static string Browse => Get(nameof(Browse));
    public static string ResetToDefaults => Get(nameof(ResetToDefaults));
    public static string Cancel => Get(nameof(Cancel));
    public static string Ok => Get(nameof(Ok));
    public static string SettingsNote => Get(nameof(SettingsNote));
    public static string CustomRatioTitle => Get(nameof(CustomRatioTitle));
    public static string CustomRatioPrompt => Get(nameof(CustomRatioPrompt));
    public static string WidthLabel => Get(nameof(WidthLabel));
    public static string HeightLabel => Get(nameof(HeightLabel));
    public static string InvalidInputTitle => Get(nameof(InvalidInputTitle));
    public static string InvalidNumberMessage => Get(nameof(InvalidNumberMessage));
    public static string InvalidRatioMessage => Get(nameof(InvalidRatioMessage));
    public static string InvalidResolutionMessage => Get(nameof(InvalidResolutionMessage));
    public static string AboutTitle => Get(nameof(AboutTitle));
    public static string AboutVersionFormat => Get(nameof(AboutVersionFormat));
    public static string AboutDescription => Get(nameof(AboutDescription));
    public static string AboutLicense => Get(nameof(AboutLicense));
    public static string Close => Get(nameof(Close));
    public static string ConfirmSwitchFolderTitle => Get(nameof(ConfirmSwitchFolderTitle));
    public static string ConfirmSwitchFolderMessage => Get(nameof(ConfirmSwitchFolderMessage));
    public static string ErrorTitle => Get(nameof(ErrorTitle));
    public static string LoadFailedMessage => Get(nameof(LoadFailedMessage));
    public static string RotateFailedMessage => Get(nameof(RotateFailedMessage));
    public static string RotatingFileFormat => Get(nameof(RotatingFileFormat));
    public static string SaveFailedMessage => Get(nameof(SaveFailedMessage));
    public static string FolderOpenFailed => Get(nameof(FolderOpenFailed));
    public static string NoImagesInFolder => Get(nameof(NoImagesInFolder));
    public static string UpscaleLimitedMessage => Get(nameof(UpscaleLimitedMessage));
    public static string SaveCompletedFormat => Get(nameof(SaveCompletedFormat));
    public static string FileFilterJpeg => Get(nameof(FileFilterJpeg));
    public static string FileFilterPng => Get(nameof(FileFilterPng));
    public static string FileFilterWebp => Get(nameof(FileFilterWebp));
    public static string SaveAsDialogTitle => Get(nameof(SaveAsDialogTitle));
    public static string SelectFolderTitle => Get(nameof(SelectFolderTitle));
    public static string SelectSaveDirectoryTitle => Get(nameof(SelectSaveDirectoryTitle));
    public static string RatioChanged => Get(nameof(RatioChanged));
    public static string SettingsSaveFailedFormat => Get(nameof(SettingsSaveFailedFormat));
    public static string CannotSaveWhileBusy => Get(nameof(CannotSaveWhileBusy));
    public static string NoImageSelected => Get(nameof(NoImageSelected));
    public static string ThumbnailWarning => Get(nameof(ThumbnailWarning));
    public static string SwapDimensions => Get(nameof(SwapDimensions));
    public static string OutputFormatJpeg => Get(nameof(OutputFormatJpeg));
    public static string OutputFormatPng => Get(nameof(OutputFormatPng));
    public static string OutputFormatWebp => Get(nameof(OutputFormatWebp));
    public static string ResolutionLongEdge => Get(nameof(ResolutionLongEdge));
    public static string ResolutionFixedSize => Get(nameof(ResolutionFixedSize));
    public static string FrameLabelFormat => Get(nameof(FrameLabelFormat));
    public static string CurrentRatioFormat => Get(nameof(CurrentRatioFormat));
    public static string ToolbarCustomRatioInput => Get(nameof(ToolbarCustomRatioInput));
    public static string CustomRatioEditTooltip => Get(nameof(CustomRatioEditTooltip));
    public static string CustomModeEntered => Get(nameof(CustomModeEntered));
}
