using System.Globalization;
using System.Windows;
using ImgEditor.Models;
using ImgEditor.Resources;

namespace ImgEditor.Views;

public partial class CustomRatioWindow : Window
{
    public CustomRatioWindow(AspectRatio current)
    {
        InitializeComponent();
        WidthBox.Text = current.Width.ToString("0.###", CultureInfo.InvariantCulture);
        HeightBox.Text = current.Height.ToString("0.###", CultureInfo.InvariantCulture);
    }

    public AspectRatio? Result { get; private set; }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        WidthBox.Focus();
        WidthBox.SelectAll();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (!AspectRatio.TryParse(WidthBox.Text, HeightBox.Text, out var ratio) || ratio is null)
        {
            MessageBox.Show(
                this,
                Strings.InvalidRatioMessage,
                Strings.InvalidInputTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        Result = ratio;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
