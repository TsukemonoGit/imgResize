using System.Windows;
using ImgEditor.Resources;

namespace ImgEditor.Views;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();

        var version = typeof(AboutWindow).Assembly.GetName().Version;
        var text = version is null ? "1.0.0" : version.ToString(3);
        VersionText.Text = string.Format(Strings.AboutVersionFormat, text);
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
