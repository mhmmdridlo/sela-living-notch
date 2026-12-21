using System.Windows;

namespace Sela.App.Shell;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var workArea = SystemParameters.WorkArea;
        Left = workArea.Left + (workArea.Width - Width) / 2;
        Top = workArea.Top + 8;
    }
}
