using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ImgEditor.Models;
using ImgEditor.Resources;
using ImgEditor.Services;
using ImgEditor.Views;
using Microsoft.Win32;

namespace ImgEditor;

public partial class MainWindow : Window
{
    private enum EditorState
    {
        Empty,
        Loading,
        Editing,
        Saving,
        Error,
    }

    private readonly SettingsService _settingsService = new();
    private readonly AppSettings _settings;
    private List<ImageItem> _items = new();
    private LoadedImage? _currentImage;
    private ImageItem? _currentItem;
    private CancellationTokenSource? _loadCts;
    private EditorState _state = EditorState.Empty;
    private string? _workingDirectory;
    private string _statusMessage = Strings.FolderNotSelected;
    private bool _suppressEvents = true;
    private bool _suppressSelection;
    private bool _primaryIsWidth = true;
    private bool _isCustomRatio;

    public MainWindow()
    {
        _settings = _settingsService.Load();

        InitializeComponent();

        FileList.ItemsSource = _items;
        InitializeToolbar();

        _suppressEvents = false;
        SetState(EditorState.Empty);
        UpdateWindowTitle();
        UpdateFileListHeader();
        UpdateStatus();
    }

    private void InitializeToolbar()
    {
        _suppressEvents = true;
        try
        {
            FormatCombo.Items.Add(new ComboBoxItem { Content = Strings.OutputFormatJpeg, Tag = OutputFormat.Jpeg });
            FormatCombo.Items.Add(new ComboBoxItem { Content = Strings.OutputFormatPng, Tag = OutputFormat.Png });
            FormatCombo.Items.Add(new ComboBoxItem { Content = Strings.OutputFormatWebp, Tag = OutputFormat.Webp });

            ResolutionModeCombo.Items.Add(new ComboBoxItem { Content = Strings.ResolutionLongEdge, Tag = ResolutionMode.LongEdge });
            ResolutionModeCombo.Items.Add(new ComboBoxItem { Content = Strings.ResolutionFixedSize, Tag = ResolutionMode.FixedSize });

            SelectComboByTag(FormatCombo, _settings.Output.Format);
            SelectComboByTag(ResolutionModeCombo, _settings.Output.Mode);
            _isCustomRatio = !_settings.Ratio.IsPreset;
            UpdateResolutionFields();
            UpdateRatioButtonsCore();
            ApplyCropRatio();
        }
        finally
        {
            _suppressEvents = false;
        }
    }

    private static void SelectComboByTag(ComboBox combo, object tag)
    {
        foreach (var item in combo.Items)
        {
            if (item is ComboBoxItem { Tag: not null } comboItem && Equals(comboItem.Tag, tag))
            {
                combo.SelectedItem = comboItem;
                return;
            }
        }
    }

    private void UpdateToolbarFromSettings()
    {
        var previous = _suppressEvents;
        _suppressEvents = true;
        try
        {
            SelectComboByTag(FormatCombo, _settings.Output.Format);
            SelectComboByTag(ResolutionModeCombo, _settings.Output.Mode);
            UpdateResolutionFields();
            UpdateRatioButtonsCore();
            ApplyCropRatio();
        }
        finally
        {
            _suppressEvents = previous;
        }
    }

    /// <summary>
    /// 現在の比率設定をトリミング枠へ反映する。
    /// カスタム比率のときだけ四隅ドラッグを許可し、プリセットでは固定のままにする。
    /// </summary>
    private void ApplyCropRatio()
    {
        Crop.AspectRatio = _settings.Ratio.Value;
        Crop.FrameLabel = string.Format(Strings.FrameLabelFormat, _settings.Ratio);
        Crop.IsRatioAdjustable = _isCustomRatio;
    }

    private void UpdateResolutionFields()
    {
        LongEdgeBox.Text = _settings.Output.LongEdge.ToString(CultureInfo.CurrentCulture);
        FixedWidthBox.Text = _settings.Output.Width.ToString(CultureInfo.CurrentCulture);
        FixedHeightBox.Text = _settings.Output.Height.ToString(CultureInfo.CurrentCulture);

        // 比率優先のため、基準にしていない側は読み取り専用にする。
        FixedWidthBox.IsReadOnly = !_primaryIsWidth;
        FixedHeightBox.IsReadOnly = _primaryIsWidth;
        FixedWidthBox.Background = _primaryIsWidth
            ? (Brush)FindResource("SurfaceBrush")
            : (Brush)FindResource("PanelHeaderBrush");
        FixedHeightBox.Background = _primaryIsWidth
            ? (Brush)FindResource("PanelHeaderBrush")
            : (Brush)FindResource("SurfaceBrush");
        FixedWidthBox.Foreground = _primaryIsWidth
            ? (Brush)FindResource("TextPrimaryBrush")
            : (Brush)FindResource("TextMutedBrush");
        FixedHeightBox.Foreground = _primaryIsWidth
            ? (Brush)FindResource("TextMutedBrush")
            : (Brush)FindResource("TextPrimaryBrush");

        var fixedSize = _settings.Output.Mode == ResolutionMode.FixedSize;
        LongEdgePanel.Visibility = fixedSize ? Visibility.Collapsed : Visibility.Visible;
        FixedSizePanel.Visibility = fixedSize ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateRatioButtonsCore()
    {
        var previous = _suppressEvents;
        _suppressEvents = true;
        try
        {
            var ratio = _settings.Ratio;
            var presetMode = !_isCustomRatio;
            Ratio1x1.IsChecked = presetMode && ratio.Equals(new AspectRatio(1, 1));
            Ratio4x3.IsChecked = presetMode && ratio.Equals(new AspectRatio(4, 3));
            Ratio3x2.IsChecked = presetMode && ratio.Equals(new AspectRatio(3, 2));
            Ratio16x9.IsChecked = presetMode && ratio.Equals(new AspectRatio(16, 9));

            var custom = _isCustomRatio;
            if (custom)
            {
                CustomRatioButton.Background = (Brush)FindResource("AccentBrush");
                CustomRatioButton.BorderBrush = (Brush)FindResource("AccentBrush");
                CustomRatioButton.Foreground = Brushes.White;
                CustomRatioButton.FontWeight = FontWeights.SemiBold;
            }
            else
            {
                CustomRatioButton.Background = (Brush)FindResource("SurfaceBrush");
                CustomRatioButton.BorderBrush = (Brush)FindResource("ButtonBorderBrush");
                CustomRatioButton.Foreground = (Brush)FindResource("TextPrimaryBrush");
                CustomRatioButton.FontWeight = FontWeights.Normal;
            }

            CurrentRatioText.Text = string.Format(Strings.CurrentRatioFormat, ratio);
        }
        finally
        {
            _suppressEvents = previous;
        }
    }

    private void UpdateWindowTitle()
    {
        if (string.IsNullOrWhiteSpace(_workingDirectory))
        {
            Title = Strings.WindowTitleEmpty;
            return;
        }

        var folderName = Path.GetFileName(
            _workingDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        if (string.IsNullOrEmpty(folderName))
        {
            folderName = _workingDirectory;
        }

        Title = string.Format(Strings.WindowTitle, folderName, _items.Count);
    }

    private void UpdateFileListHeader()
    {
        FileListHeader.Text = string.Format(Strings.FileListHeaderFormat, _items.Count);
        NoImagesText.Visibility = _items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateStatus()
    {
        StatusFile.Text = _currentItem?.FileName ?? string.Empty;
        StatusSize.Text = _currentItem is { HasDimensions: true }
            ? $"{_currentItem.OriginalWidth}×{_currentItem.OriginalHeight}"
            : string.Empty;
        StatusZoom.Text = _currentItem is not null
            ? string.Format(Strings.ZoomFormat, Math.Round(Crop.Zoom * 100d))
            : string.Empty;
        StatusSaved.Text = _currentItem?.LastSavedAt is DateTime savedAt
            ? string.Format(Strings.LastSavedFormat, savedAt.ToString("HH:mm"))
            : string.Empty;
        StatusMessage.Text = _statusMessage;
    }

    private void SetState(EditorState state)
    {
        _state = state;
        var hasImage = _currentImage is not null;
        var busy = state is EditorState.Loading or EditorState.Saving;

        EmptyOverlay.Visibility = state == EditorState.Empty || (state == EditorState.Error && !hasImage)
            ? Visibility.Visible
            : Visibility.Collapsed;
        BusyOverlay.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;

        Crop.IsEnabled = state == EditorState.Editing;
        FileList.IsEnabled = !busy;
        OpenFolderButton.IsEnabled = !busy;
        MenuOpenFolder.IsEnabled = !busy;
        RatioPanel.IsEnabled = !busy;
        CustomRatioButton.IsEnabled = !busy;
        FormatCombo.IsEnabled = !busy;
        ResolutionModeCombo.IsEnabled = !busy;
        LongEdgePanel.IsEnabled = !busy;
        FixedSizePanel.IsEnabled = !busy;
        MenuChangeRatio.IsEnabled = !busy;

        var canSave = !busy && hasImage;
        SaveButton.IsEnabled = canSave;
        SaveAsButton.IsEnabled = canSave;
        MenuSave.IsEnabled = canSave;
        MenuSaveAs.IsEnabled = canSave;
        MenuResetView.IsEnabled = canSave;

        var canRotate = state == EditorState.Editing && hasImage;
        RotateLeftButton.IsEnabled = canRotate;
        RotateRightButton.IsEnabled = canRotate;
        MenuRotateLeft.IsEnabled = canRotate;
        MenuRotateRight.IsEnabled = canRotate;
    }

    private void SaveSettings()
    {
        try
        {
            _settingsService.Save(_settings);
        }
        catch (Exception ex)
        {
            _statusMessage = string.Format(Strings.SettingsSaveFailedFormat, ex.Message);
            UpdateStatus();
        }
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(_settings.LastWorkingDirectory)
            && Directory.Exists(_settings.LastWorkingDirectory))
        {
            await LoadFolderAsync(_settings.LastWorkingDirectory);
            return;
        }

        SetState(EditorState.Empty);
        _statusMessage = Strings.FolderNotSelected;
        UpdateStatus();
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _loadCts?.Cancel();
        _currentImage?.Dispose();
        _currentImage = null;
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if ((e.KeyboardDevice.Modifiers & ModifierKeys.Control) == 0)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.O:
                OpenFolder_Click(this, new RoutedEventArgs());
                e.Handled = true;
                break;
            case Key.S:
                if ((e.KeyboardDevice.Modifiers & ModifierKeys.Shift) != 0)
                {
                    SaveAs_Click(this, new RoutedEventArgs());
                }
                else
                {
                    Save_Click(this, new RoutedEventArgs());
                }

                e.Handled = true;
                break;
            case Key.R:
                ResetView_Click(this, new RoutedEventArgs());
                e.Handled = true;
                break;
        }
    }

    private async void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        if (_state is EditorState.Loading or EditorState.Saving)
        {
            return;
        }

        if (!ConfirmDiscardChanges())
        {
            return;
        }

        var dialog = new OpenFolderDialog { Title = Strings.SelectFolderTitle };
        var initialDirectory = _workingDirectory;
        if (string.IsNullOrWhiteSpace(initialDirectory) || !Directory.Exists(initialDirectory))
        {
            initialDirectory = _settings.LastWorkingDirectory;
        }

        if (!string.IsNullOrWhiteSpace(initialDirectory) && Directory.Exists(initialDirectory))
        {
            dialog.InitialDirectory = initialDirectory;
        }

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        await LoadFolderAsync(dialog.FolderName);
    }

    private bool ConfirmDiscardChanges()
    {
        if (!_items.Any(item => item.IsDirty))
        {
            return true;
        }

        return MessageBox.Show(
            this,
            Strings.ConfirmSwitchFolderMessage,
            Strings.ConfirmSwitchFolderTitle,
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning) == MessageBoxResult.Yes;
    }

    private async Task LoadFolderAsync(string directory)
    {
        if (_state is EditorState.Loading or EditorState.Saving)
        {
            return;
        }

        _loadCts?.Cancel();
        SaveCurrentViewState();
        DisposeCurrentImage();
        _currentItem = null;
        _suppressSelection = true;
        FileList.ItemsSource = null;
        _suppressSelection = false;

        _items = new List<ImageItem>();
        _workingDirectory = directory;
        _settings.LastWorkingDirectory = directory;
        SaveSettings();
        UpdateWindowTitle();
        UpdateFileListHeader();

        SetState(EditorState.Loading);
        BusyText.Text = Strings.Loading;
        _statusMessage = Strings.Loading;
        UpdateStatus();

        IReadOnlyList<string> files;
        try
        {
            files = await Task.Run(() => ImageFileScanner.Scan(directory));
        }
        catch (Exception ex)
        {
            SetState(EditorState.Empty);
            _statusMessage = string.Format(Strings.FolderOpenFailed, ex.Message);
            UpdateStatus();
            MessageBox.Show(
                this,
                string.Format(Strings.FolderOpenFailed, ex.Message),
                Strings.ErrorTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        foreach (var file in files)
        {
            _items.Add(new ImageItem(file));
        }

        _suppressSelection = true;
        FileList.ItemsSource = _items;
        _suppressSelection = false;
        UpdateWindowTitle();
        UpdateFileListHeader();

        if (_items.Count == 0)
        {
            SetState(EditorState.Empty);
            _statusMessage = Strings.NoImagesInFolder;
            UpdateStatus();
            return;
        }

        FileList.SelectedIndex = 0;
    }

    private async void FileList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressSelection)
        {
            return;
        }

        if (FileList.SelectedItem is ImageItem item)
        {
            await LoadItemAsync(item);
        }
    }

    private async Task LoadItemAsync(ImageItem item)
    {
        if (_state == EditorState.Saving)
        {
            return;
        }

        _loadCts?.Cancel();
        var cts = new CancellationTokenSource();
        _loadCts = cts;

        SaveCurrentViewState();
        DisposeCurrentImage();
        _currentItem = null;

        SetState(EditorState.Loading);
        BusyText.Text = string.Format(Strings.LoadingFileFormat, item.FileName);
        _statusMessage = BusyText.Text;
        UpdateStatus();

        try
        {
            var loaded = await Task.Run(() => ImageProcessor.Load(item.FilePath, item.RotationDegrees), cts.Token);
            if (cts.IsCancellationRequested || !ReferenceEquals(FileList.SelectedItem, item))
            {
                loaded.Dispose();
                return;
            }

            _currentImage = loaded;
            _currentItem = item;
            item.SetDimensions(loaded.Width, loaded.Height);
            item.Thumbnail ??= loaded.Thumbnail;
            item.ThumbnailFailed = false;

            ApplyCropRatio();
            Crop.Source = loaded.Preview;
            Crop.SetViewState(item.ViewState.Zoom, item.ViewState.CenterX, item.ViewState.CenterY);

            _statusMessage = Strings.Ready;
            SetState(EditorState.Editing);
            UpdateStatus();
        }
        catch (Exception ex)
        {
            if (cts.IsCancellationRequested)
            {
                return;
            }

            SetState(EditorState.Error);
            _statusMessage = string.Format(Strings.LoadFailedMessage, ex.Message);
            UpdateStatus();
            MessageBox.Show(
                this,
                string.Format(Strings.LoadFailedMessage, ex.Message),
                Strings.ErrorTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            if (ReferenceEquals(_loadCts, cts))
            {
                cts.Dispose();
                _loadCts = null;
            }
        }
    }

    private void SaveCurrentViewState()
    {
        if (_currentItem is null)
        {
            return;
        }

        _currentItem.ViewState.Zoom = Crop.Zoom;
        _currentItem.ViewState.CenterX = Crop.CenterX;
        _currentItem.ViewState.CenterY = Crop.CenterY;
    }

    private void DisposeCurrentImage()
    {
        Crop.Source = null;
        _currentImage?.Dispose();
        _currentImage = null;
    }

    private async void Thumbnail_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is Image { DataContext: ImageItem item })
        {
            await EnsureThumbnailAsync(item);
        }
    }

    private async void Thumbnail_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is ImageItem item)
        {
            await EnsureThumbnailAsync(item);
        }
    }

    private static async Task EnsureThumbnailAsync(ImageItem item)
    {
        if (item.Thumbnail is not null || item.ThumbnailLoading)
        {
            return;
        }

        item.ThumbnailLoading = true;
        try
        {
            var rotation = item.RotationDegrees;
            var result = await Task.Run(() => ImageProcessor.LoadThumbnail(item.FilePath, rotation));
            if (result is null)
            {
                item.ThumbnailFailed = true;
                return;
            }

            // 読み込み中に回転された場合は、回転処理側が新しい向きのサムネイルを設定済み。
            if (item.RotationDegrees != rotation)
            {
                return;
            }

            item.SetDimensions(result.OriginalWidth, result.OriginalHeight);
            item.Thumbnail = result.Image;
            item.ThumbnailFailed = false;
        }
        catch
        {
            item.ThumbnailFailed = true;
        }
        finally
        {
            item.ThumbnailLoading = false;
        }
    }

    private void Crop_ViewChanged(object? sender, EventArgs e)
    {
        if (_currentItem is null)
        {
            return;
        }

        _currentItem.ViewState.Zoom = Crop.Zoom;
        _currentItem.ViewState.CenterX = Crop.CenterX;
        _currentItem.ViewState.CenterY = Crop.CenterY;

        if (_state == EditorState.Editing)
        {
            _currentItem.IsDirty = true;
        }

        UpdateStatus();
    }

    private void Crop_RatioChanged(object? sender, double ratio)
    {
        var aspect = AspectRatio.FromValue(ratio);
        if (!aspect.IsValid)
        {
            return;
        }

        _settings.Ratio = aspect;
        _isCustomRatio = true;
        Crop.FrameLabel = string.Format(Strings.FrameLabelFormat, aspect);
        Crop.IsRatioAdjustable = true;

        // 比率は全画像共通のため、ドラッグ中でも全件を未保存として扱う。
        foreach (var item in _items)
        {
            item.IsDirty = true;
        }

        UpdateRatioButtonsCore();
        _statusMessage = Strings.RatioChanged;
        UpdateStatus();
    }

    private void Crop_RatioChangeCompleted(object? sender, EventArgs e)
    {
        // ドラッグ中は保存処理を遅延し、終了時にまとめて確定・永続化する。
        _settings.Output.Normalize(_settings.Ratio);
        UpdateResolutionFields();
        SaveSettings();
        UpdateStatus();
    }

    private void ResetView_Click(object sender, RoutedEventArgs e)
    {
        if (_currentImage is null || _currentItem is null)
        {
            return;
        }

        Crop.ResetView();
        UpdateStatus();
    }

    private async void RotateLeft_Click(object sender, RoutedEventArgs e) => await RotateAsync(clockwise: false);

    private async void RotateRight_Click(object sender, RoutedEventArgs e) => await RotateAsync(clockwise: true);

    /// <summary>
    /// 選択中の画像を 90 度回転する。
    /// 画像本体を回転させるため、プレビュー・トリミング座標・書き出し結果の向きが一致する。
    /// </summary>
    private async Task RotateAsync(bool clockwise)
    {
        if (_state != EditorState.Editing || _currentImage is null || _currentItem is null)
        {
            return;
        }

        var loaded = _currentImage;
        var item = _currentItem;

        SetState(EditorState.Loading);
        BusyText.Text = string.Format(Strings.RotatingFileFormat, item.FileName);
        _statusMessage = BusyText.Text;
        UpdateStatus();

        try
        {
            await Task.Run(() => ImageProcessor.Rotate90(loaded, clockwise));

            // 回転中に選択が変わっていた場合は、古い画像の結果を UI へ反映しない。
            if (!ReferenceEquals(_currentImage, loaded) || !ReferenceEquals(_currentItem, item))
            {
                return;
            }

            // 回転後は向きが変わるため、位置とズームをリセットして枠全体を見せる。
            item.RotationDegrees = ImageProcessor.NormalizeRotation(item.RotationDegrees + (clockwise ? 90 : -90));
            item.ViewState.Reset();
            item.SetDimensions(loaded.Width, loaded.Height);
            item.Thumbnail = loaded.Thumbnail;
            item.ThumbnailFailed = false;
            item.IsDirty = true;

            Crop.Source = loaded.Preview;
            Crop.SetViewState(1d, 0.5d, 0.5d);

            _statusMessage = Strings.Ready;
            SetState(EditorState.Editing);
            UpdateStatus();
        }
        catch (Exception ex)
        {
            SetState(EditorState.Error);
            _statusMessage = string.Format(Strings.RotateFailedMessage, ex.Message);
            UpdateStatus();
            MessageBox.Show(
                this,
                _statusMessage,
                Strings.ErrorTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void RatioPreset_Checked(object sender, RoutedEventArgs e)
    {
        if (_suppressEvents)
        {
            return;
        }

        if (sender is RadioButton { Tag: string tag } && AspectRatio.TryParse(tag, out var ratio) && ratio is not null)
        {
            ApplyRatio(ratio, markDirty: true, isCustom: false);
        }
    }

    private void RatioMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: string tag } && AspectRatio.TryParse(tag, out var ratio) && ratio is not null)
        {
            ApplyRatio(ratio, markDirty: true, isCustom: false);
        }
    }

    /// <summary>
    /// ツールバーの「カスタム」ボタン。ダイアログは開かず、現在の比率のままカスタムモードへ入る。
    /// 具体的な W:H を入力したい場合は隣の「W:H…」ボタンまたは編集メニューを使う。
    /// </summary>
    private void CustomRatio_Click(object sender, RoutedEventArgs e)
    {
        if (_isCustomRatio)
        {
            // すでにカスタムモードの場合は現在の比率を維持する。
            UpdateRatioButtonsCore();
            return;
        }

        _isCustomRatio = true;
        ApplyCropRatio();
        UpdateRatioButtonsCore();
        SaveSettings();
        _statusMessage = Strings.CustomModeEntered;
        UpdateStatus();
    }

    /// <summary>W:H を直接入力してカスタム比率を確定する。</summary>
    private void CustomRatioInput_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new CustomRatioWindow(_settings.Ratio) { Owner = this };
        if (dialog.ShowDialog() == true && dialog.Result is not null)
        {
            ApplyRatio(dialog.Result, markDirty: true, isCustom: true);
        }
        else
        {
            UpdateRatioButtonsCore();
        }
    }

    private void ApplyRatio(AspectRatio ratio, bool markDirty, bool isCustom)
    {
        if (!ratio.IsValid)
        {
            return;
        }

        _isCustomRatio = isCustom;
        _settings.Ratio = ratio.Clone();
        _settings.Output.Normalize(ratio);
        ApplyCropRatio();

        foreach (var item in _items)
        {
            item.ViewState.Reset();
            if (markDirty)
            {
                item.IsDirty = true;
            }
        }

        if (_currentItem is not null)
        {
            Crop.SetViewState(1d, 0.5d, 0.5d);
        }

        UpdateRatioButtonsCore();
        UpdateResolutionFields();
        SaveSettings();
        _statusMessage = Strings.RatioChanged;
        UpdateStatus();
    }

    private void FormatCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressEvents)
        {
            return;
        }

        if (FormatCombo.SelectedItem is ComboBoxItem { Tag: OutputFormat format })
        {
            _settings.Output.Format = format;
            SaveSettings();
        }
    }

    private void ResolutionModeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressEvents)
        {
            return;
        }

        if (ResolutionModeCombo.SelectedItem is ComboBoxItem { Tag: ResolutionMode mode })
        {
            _settings.Output.Mode = mode;
            _settings.Output.Normalize(_settings.Ratio);
            UpdateResolutionFields();
            SaveSettings();
        }
    }

    private void LongEdgeBox_LostFocus(object sender, RoutedEventArgs e) => CommitLongEdge();

    private void FixedSizeBox_LostFocus(object sender, RoutedEventArgs e) => CommitFixedSize();

    private void ResolutionBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }

        if (ReferenceEquals(sender, LongEdgeBox))
        {
            CommitLongEdge();
        }
        else if (ReferenceEquals(sender, FixedWidthBox) || ReferenceEquals(sender, FixedHeightBox))
        {
            CommitFixedSize();
        }

        e.Handled = true;
    }

    private void SwapFixed_Click(object sender, RoutedEventArgs e)
    {
        _primaryIsWidth = !_primaryIsWidth;
        UpdateResolutionFields();
    }

    private void CommitLongEdge()
    {
        if (_suppressEvents)
        {
            return;
        }

        if (AspectRatio.TryParsePositiveInt(LongEdgeBox.Text, out var value))
        {
            _settings.Output.LongEdge = value;
            SaveSettings();
        }
        else
        {
            LongEdgeBox.Text = _settings.Output.LongEdge.ToString(CultureInfo.CurrentCulture);
            _statusMessage = Strings.InvalidResolutionMessage;
            UpdateStatus();
        }
    }

    private void CommitFixedSize()
    {
        if (_suppressEvents)
        {
            return;
        }

        var ratio = _settings.Ratio.Value;
        var box = _primaryIsWidth ? FixedWidthBox : FixedHeightBox;

        if (AspectRatio.TryParsePositiveInt(box.Text, out var value))
        {
            if (_primaryIsWidth)
            {
                _settings.Output.Width = value;
                _settings.Output.Height = Math.Max(
                    1,
                    (int)Math.Round(value / ratio, MidpointRounding.AwayFromZero));
            }
            else
            {
                _settings.Output.Height = value;
                _settings.Output.Width = Math.Max(
                    1,
                    (int)Math.Round(value * ratio, MidpointRounding.AwayFromZero));
            }

            UpdateResolutionFields();
            SaveSettings();
        }
        else
        {
            UpdateResolutionFields();
            _statusMessage = Strings.InvalidResolutionMessage;
            UpdateStatus();
        }
    }

    private async void Save_Click(object sender, RoutedEventArgs e) => await SaveAsync(saveAs: false);

    private async void SaveAs_Click(object sender, RoutedEventArgs e) => await SaveAsync(saveAs: true);

    private async Task SaveAsync(bool saveAs)
    {
        if (_state is EditorState.Loading or EditorState.Saving)
        {
            return;
        }

        if (_currentImage is null || _currentItem is null)
        {
            MessageBox.Show(this, Strings.NoImageSelected, Strings.ErrorTitle, MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        SaveCurrentViewState();

        var format = _settings.Output.Format;
        string targetPath;

        if (saveAs)
        {
            var saveDirectory = ResolveSaveDirectory();
            var defaultPath = SavePathResolver.GetDefaultSaveAsPath(saveDirectory, _currentItem.FilePath, format);
            var dialog = CreateSaveDialog(saveDirectory, Path.GetFileName(defaultPath), format);
            if (dialog.ShowDialog(this) != true)
            {
                return;
            }

            targetPath = EnsureExtensionForFormat(dialog.FileName, format);
        }
        else
        {
            targetPath = SavePathResolver.ResolveOverwritePath(_currentItem.FilePath, format);
            if (_settings.ConfirmSaveDirectory)
            {
                var directory = Path.GetDirectoryName(targetPath) ?? ResolveSaveDirectory();
                var dialog = CreateSaveDialog(directory, Path.GetFileName(targetPath), format);
                if (dialog.ShowDialog(this) != true)
                {
                    return;
                }

                targetPath = EnsureExtensionForFormat(dialog.FileName, format);
            }
        }

        var crop = Crop.GetCropRectPixels(_currentImage.Width, _currentImage.Height);
        var outputSize = OutputSizeCalculator.Calculate(
            _settings.Output,
            _settings.Ratio,
            crop.Width,
            crop.Height,
            _settings.AllowUpscale);

        if (outputSize.Width <= 0 || outputSize.Height <= 0)
        {
            MessageBox.Show(this, Strings.InvalidResolutionMessage, Strings.InvalidInputTitle, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var image = _currentImage.Image;
        var item = _currentItem;
        SetState(EditorState.Saving);
        BusyText.Text = string.Format(Strings.SavingFileFormat, item.FileName);
        _statusMessage = BusyText.Text;
        UpdateStatus();

        try
        {
            await Task.Run(() => ImageProcessor.Export(
                image,
                crop,
                outputSize.Width,
                outputSize.Height,
                format,
                _settings.Output.Quality,
                targetPath));

            item.IsDirty = false;
            item.LastSavedAt = DateTime.Now;

            // 元ファイルを置き換えた場合のみ、一覧のサイズを保存後の実サイズへ更新する。
            // 別名保存や形式変更では元ファイルが残るため、表示は元サイズのまま維持する。
            if (string.Equals(
                    Path.GetFullPath(targetPath),
                    Path.GetFullPath(item.FilePath),
                    StringComparison.OrdinalIgnoreCase))
            {
                item.SetDimensions(outputSize.Width, outputSize.Height);

                // 上書き保存で回転がファイルへ焼き込まれたため、次回読み込み時の二重適用を防ぐ。
                item.RotationDegrees = 0;
            }

            _statusMessage = string.Format(Strings.SaveCompletedFormat, Path.GetFileName(targetPath));
            if (outputSize.UpscaleLimited)
            {
                _statusMessage += " " + Strings.UpscaleLimitedMessage;
            }

            SetState(EditorState.Editing);
            UpdateStatus();
        }
        catch (Exception ex)
        {
            SetState(EditorState.Error);
            // 保存先が分かるようにファイル名を含める（権限エラー時の調査を容易にする）。
            _statusMessage = string.Format(
                Strings.SaveFailedMessage,
                $"{Path.GetFileName(targetPath)}: {ex.Message}");
            UpdateStatus();
            MessageBox.Show(
                this,
                _statusMessage,
                Strings.ErrorTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private string ResolveSaveDirectory()
    {
        if (!string.IsNullOrWhiteSpace(_settings.SaveDirectory) && Directory.Exists(_settings.SaveDirectory))
        {
            return _settings.SaveDirectory;
        }

        if (!string.IsNullOrWhiteSpace(_workingDirectory) && Directory.Exists(_workingDirectory))
        {
            return _workingDirectory;
        }

        var pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        return Directory.Exists(pictures) ? pictures : Environment.CurrentDirectory;
    }

    private static SaveFileDialog CreateSaveDialog(string directory, string fileName, OutputFormat format)
    {
        var dialog = new SaveFileDialog
        {
            Title = Strings.SaveAsDialogTitle,
            Filter = GetFilter(format),
            DefaultExt = SavePathResolver.GetExtension(format),
            AddExtension = true,
            OverwritePrompt = true,
            FileName = fileName,
        };

        if (!string.IsNullOrWhiteSpace(directory) && Directory.Exists(directory))
        {
            dialog.InitialDirectory = directory;
        }

        return dialog;
    }

    private static string GetFilter(OutputFormat format) => format switch
    {
        OutputFormat.Jpeg => Strings.FileFilterJpeg,
        OutputFormat.Png => Strings.FileFilterPng,
        OutputFormat.Webp => Strings.FileFilterWebp,
        _ => Strings.FileFilterJpeg,
    };

    private static string EnsureExtensionForFormat(string path, OutputFormat format)
    {
        var extension = Path.GetExtension(path);
        var matches = format switch
        {
            OutputFormat.Jpeg => extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
                                 || extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase),
            OutputFormat.Png => extension.Equals(".png", StringComparison.OrdinalIgnoreCase),
            OutputFormat.Webp => extension.Equals(".webp", StringComparison.OrdinalIgnoreCase),
            _ => false,
        };

        return matches ? path : Path.ChangeExtension(path, SavePathResolver.GetExtension(format));
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsWindow(_settings.Clone(), _workingDirectory) { Owner = this };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        var oldRatio = _settings.Ratio.Value;
        var result = dialog.Result;
        _settings.Output = result.Output.Clone();
        _settings.AllowUpscale = result.AllowUpscale;
        _settings.ConfirmSaveDirectory = result.ConfirmSaveDirectory;
        _settings.SaveDirectory = result.SaveDirectory;
        _settings.Ratio = result.Ratio.Clone();
        _settings.Normalize();

        var ratioChanged = Math.Abs(oldRatio - _settings.Ratio.Value) > 1e-9;
        UpdateToolbarFromSettings();
        if (ratioChanged)
        {
            ApplyRatio(_settings.Ratio, markDirty: true, isCustom: !_settings.Ratio.IsPreset);
        }
        else
        {
            SaveSettings();
            UpdateStatus();
        }
    }

    private void About_Click(object sender, RoutedEventArgs e)
    {
        new AboutWindow { Owner = this }.ShowDialog();
    }

    private void Exit_Click(object sender, RoutedEventArgs e) => Close();
}
