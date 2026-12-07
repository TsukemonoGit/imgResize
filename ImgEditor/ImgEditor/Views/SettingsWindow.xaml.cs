using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ImgEditor.Models;
using ImgEditor.Resources;
using Microsoft.Win32;

namespace ImgEditor.Views;

public partial class SettingsWindow : Window
{
    private readonly string? _workingDirectory;
    private AppSettings _working;
    private bool _primaryIsWidth = true;
    private bool _suppress = true;

    public SettingsWindow(AppSettings settings, string? workingDirectory)
    {
        InitializeComponent();

        _workingDirectory = workingDirectory;
        _working = settings.Clone();
        Result = settings.Clone();

        PopulateCombos();
        LoadControls();
    }

    /// <summary>OK 時に確定した設定。呼び出し側は ShowDialog() が true のときのみ参照する。</summary>
    public AppSettings Result { get; private set; }

    private void PopulateCombos()
    {
        FormatCombo.Items.Add(new ComboBoxItem { Content = Strings.OutputFormatJpeg, Tag = OutputFormat.Jpeg });
        FormatCombo.Items.Add(new ComboBoxItem { Content = Strings.OutputFormatPng, Tag = OutputFormat.Png });
        FormatCombo.Items.Add(new ComboBoxItem { Content = Strings.OutputFormatWebp, Tag = OutputFormat.Webp });

        foreach (var preset in AspectRatio.Presets)
        {
            RatioCombo.Items.Add(new ComboBoxItem { Content = preset.ToString(), Tag = preset.ToString() });
        }

        RatioCombo.Items.Add(new ComboBoxItem { Content = Strings.Custom, Tag = "custom" });
    }

    private void LoadControls()
    {
        _suppress = true;
        try
        {
            SelectComboByTag(FormatCombo, _working.Output.Format);

            var preset = AspectRatio.Presets.FirstOrDefault(p => p.Equals(_working.Ratio));
            SelectComboByTag(RatioCombo, preset?.ToString() ?? "custom");

            QualitySlider.Value = _working.Output.Quality;
            QualityValueText.Text = _working.Output.Quality.ToString(CultureInfo.CurrentCulture);

            LongEdgeBox.Text = _working.Output.LongEdge.ToString(CultureInfo.CurrentCulture);
            WidthBox.Text = _working.Output.Width.ToString(CultureInfo.CurrentCulture);
            HeightBox.Text = _working.Output.Height.ToString(CultureInfo.CurrentCulture);
            CustomWidthBox.Text = _working.Ratio.Width.ToString("0.###", CultureInfo.InvariantCulture);
            CustomHeightBox.Text = _working.Ratio.Height.ToString("0.###", CultureInfo.InvariantCulture);

            AllowUpscaleCheck.IsChecked = _working.AllowUpscale;
            ConfirmSaveDirectoryCheck.IsChecked = _working.ConfirmSaveDirectory;
            SaveDirectoryBox.Text = _working.SaveDirectory;

            LongEdgeRadio.IsChecked = _working.Output.Mode == ResolutionMode.LongEdge;
            FixedSizeRadio.IsChecked = _working.Output.Mode == ResolutionMode.FixedSize;

            UpdateQualityEnabled();
            UpdateResolutionMode();
            UpdateRatioPanel();
            UpdatePrimaryDimension();
        }
        finally
        {
            _suppress = false;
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

    private void UpdateQualityEnabled()
    {
        QualityPanel.IsEnabled = _working.Output.Format != OutputFormat.Png;
    }

    private void UpdateResolutionMode()
    {
        var mode = LongEdgeRadio.IsChecked == true ? ResolutionMode.LongEdge : ResolutionMode.FixedSize;
        _working.Output.Mode = mode;

        var fixedSize = mode == ResolutionMode.FixedSize;
        LongEdgeBox.IsEnabled = !fixedSize;
        WidthBox.IsEnabled = fixedSize;
        HeightBox.IsEnabled = fixedSize;
        SwapButton.IsEnabled = fixedSize;
    }

    private void UpdateRatioPanel()
    {
        var custom = RatioCombo.SelectedItem is ComboBoxItem { Tag: "custom" };
        CustomRatioPanel.Visibility = custom ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdatePrimaryDimension()
    {
        WidthBox.IsReadOnly = !_primaryIsWidth;
        HeightBox.IsReadOnly = _primaryIsWidth;

        WidthBox.Background = _primaryIsWidth
            ? (Brush)FindResource("SurfaceBrush")
            : (Brush)FindResource("PanelHeaderBrush");
        HeightBox.Background = _primaryIsWidth
            ? (Brush)FindResource("PanelHeaderBrush")
            : (Brush)FindResource("SurfaceBrush");
        WidthBox.Foreground = _primaryIsWidth
            ? (Brush)FindResource("TextPrimaryBrush")
            : (Brush)FindResource("TextMutedBrush");
        HeightBox.Foreground = _primaryIsWidth
            ? (Brush)FindResource("TextMutedBrush")
            : (Brush)FindResource("TextPrimaryBrush");

        UpdateFixedDimensionsFromRatio();
    }

    private void UpdateFixedDimensionsFromRatio()
    {
        var ratio = _working.Ratio.Value;
        if (ratio <= 0)
        {
            return;
        }

        if (_primaryIsWidth)
        {
            _working.Output.Height = Math.Max(
                1,
                (int)Math.Round(_working.Output.Width / ratio, MidpointRounding.AwayFromZero));
            SetTextSilently(HeightBox, _working.Output.Height.ToString(CultureInfo.CurrentCulture));
        }
        else
        {
            _working.Output.Width = Math.Max(
                1,
                (int)Math.Round(_working.Output.Height * ratio, MidpointRounding.AwayFromZero));
            SetTextSilently(WidthBox, _working.Output.Width.ToString(CultureInfo.CurrentCulture));
        }
    }

    private void SetTextSilently(TextBox box, string text)
    {
        var previous = _suppress;
        _suppress = true;
        try
        {
            box.Text = text;
        }
        finally
        {
            _suppress = previous;
        }
    }

    private void FormatCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress)
        {
            return;
        }

        if (FormatCombo.SelectedItem is ComboBoxItem { Tag: OutputFormat format })
        {
            _working.Output.Format = format;
            UpdateQualityEnabled();
        }
    }

    private void QualitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppress)
        {
            return;
        }

        _working.Output.Quality = (int)Math.Round(QualitySlider.Value, MidpointRounding.AwayFromZero);
        QualityValueText.Text = _working.Output.Quality.ToString(CultureInfo.CurrentCulture);
    }

    private void ResolutionMode_Checked(object sender, RoutedEventArgs e)
    {
        if (_suppress)
        {
            return;
        }

        UpdateResolutionMode();
    }

    private void RatioCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress)
        {
            return;
        }

        if (RatioCombo.SelectedItem is not ComboBoxItem { Tag: string tag })
        {
            return;
        }

        if (tag == "custom")
        {
            UpdateRatioPanel();
            if (AspectRatio.TryParse(CustomWidthBox.Text, CustomHeightBox.Text, out var custom) && custom is not null)
            {
                _working.Ratio = custom;
                UpdateFixedDimensionsFromRatio();
            }

            return;
        }

        if (AspectRatio.TryParse(tag, out var ratio) && ratio is not null)
        {
            _working.Ratio = ratio;
            SetTextSilently(CustomWidthBox, ratio.Width.ToString("0.###", CultureInfo.InvariantCulture));
            SetTextSilently(CustomHeightBox, ratio.Height.ToString("0.###", CultureInfo.InvariantCulture));
            UpdateRatioPanel();
            UpdateFixedDimensionsFromRatio();
        }
    }

    private void CustomRatioBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppress || RatioCombo.SelectedItem is not ComboBoxItem { Tag: "custom" })
        {
            return;
        }

        if (AspectRatio.TryParse(CustomWidthBox.Text, CustomHeightBox.Text, out var ratio) && ratio is not null)
        {
            _working.Ratio = ratio;
            UpdateFixedDimensionsFromRatio();
        }
    }

    private void WidthBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppress || !_primaryIsWidth)
        {
            return;
        }

        if (AspectRatio.TryParsePositiveInt(WidthBox.Text, out var width))
        {
            _working.Output.Width = width;
            UpdateFixedDimensionsFromRatio();
        }
    }

    private void HeightBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppress || _primaryIsWidth)
        {
            return;
        }

        if (AspectRatio.TryParsePositiveInt(HeightBox.Text, out var height))
        {
            _working.Output.Height = height;
            UpdateFixedDimensionsFromRatio();
        }
    }

    private void LongEdgeBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppress)
        {
            return;
        }

        if (AspectRatio.TryParsePositiveInt(LongEdgeBox.Text, out var value))
        {
            _working.Output.LongEdge = value;
        }
    }

    private void SwapButton_Click(object sender, RoutedEventArgs e)
    {
        _primaryIsWidth = !_primaryIsWidth;
        UpdatePrimaryDimension();
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = Strings.SelectSaveDirectoryTitle };
        var initialDirectory = SaveDirectoryBox.Text;
        if (string.IsNullOrWhiteSpace(initialDirectory) || !Directory.Exists(initialDirectory))
        {
            initialDirectory = _workingDirectory;
        }

        if (!string.IsNullOrWhiteSpace(initialDirectory) && Directory.Exists(initialDirectory))
        {
            dialog.InitialDirectory = initialDirectory;
        }

        if (dialog.ShowDialog(this) == true)
        {
            SaveDirectoryBox.Text = dialog.FolderName;
        }
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        _working = AppSettings.CreateDefault();
        LoadControls();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (RatioCombo.SelectedItem is ComboBoxItem { Tag: "custom" })
        {
            if (!AspectRatio.TryParse(CustomWidthBox.Text, CustomHeightBox.Text, out var customRatio) || customRatio is null)
            {
                ShowInputError(Strings.InvalidRatioMessage);
                return;
            }

            _working.Ratio = customRatio;
        }

        if (_working.Output.Mode == ResolutionMode.LongEdge)
        {
            if (!AspectRatio.TryParsePositiveInt(LongEdgeBox.Text, out var longEdge))
            {
                ShowInputError(Strings.InvalidResolutionMessage);
                return;
            }

            _working.Output.LongEdge = longEdge;
        }
        else
        {
            var text = _primaryIsWidth ? WidthBox.Text : HeightBox.Text;
            if (!AspectRatio.TryParsePositiveInt(text, out var value))
            {
                ShowInputError(Strings.InvalidResolutionMessage);
                return;
            }

            if (_primaryIsWidth)
            {
                _working.Output.Width = value;
            }
            else
            {
                _working.Output.Height = value;
            }

            UpdateFixedDimensionsFromRatio();
        }

        _working.Output.Quality = (int)Math.Round(QualitySlider.Value, MidpointRounding.AwayFromZero);
        _working.AllowUpscale = AllowUpscaleCheck.IsChecked == true;
        _working.ConfirmSaveDirectory = ConfirmSaveDirectoryCheck.IsChecked == true;
        _working.SaveDirectory = SaveDirectoryBox.Text.Trim();
        _working.Output.Normalize(_working.Ratio);

        Result = _working.Clone();
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void ShowInputError(string message)
    {
        MessageBox.Show(
            this,
            message,
            Strings.InvalidInputTitle,
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
    }
}
