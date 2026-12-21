using System.Windows;
using System.Windows.Automation;

namespace Sela.App.Shell;

public partial class MainWindow : Window
{
    private const double CompactWidth = 340;
    private const double CompactHeight = 36;
    private const double ExpandedWidth = 440;
    private const double ExpandedHeight = 250;

    public MainWindow()
    {
        InitializeComponent();
        PositionAtTop();
    }

    private void ToggleDetails(object sender, RoutedEventArgs e)
    {
        var expand = DetailsPanel.Visibility != Visibility.Visible;
        if (!expand && PinButton.IsChecked == true)
        {
            return;
        }

        DetailsPanel.Visibility = expand ? Visibility.Visible : Visibility.Collapsed;
        Width = expand ? ExpandedWidth : CompactWidth;
        Height = expand ? ExpandedHeight : CompactHeight;
        AutomationProperties.SetName(SummaryButton, expand ? "Tutup panel detail" : "Buka panel detail");
        PositionAtTop();
    }

    private void OpenSettings(object sender, RoutedEventArgs e)
    {
        var settings = ((App)Application.Current).Settings;
        var dialog = new SettingsWindow(settings) { Owner = this };
        dialog.ShowDialog();
    }

    private void PositionAtTop()
    {
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Left + (workArea.Width - Width) / 2;
        Top = workArea.Top + 8;
    }
}
