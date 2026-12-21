using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Threading;

namespace Sela.App.Shell;

public partial class MainWindow : Window
{
    private const double CompactWidth = 340;
    private const double CompactHeight = 36;
    private const double ExpandedWidth = 440;
    private const double ExpandedHeight = 250;

    private readonly DispatcherTimer hoverOpenTimer = new() { Interval = TimeSpan.FromMilliseconds(180) };
    private readonly DispatcherTimer hoverCloseTimer = new() { Interval = TimeSpan.FromMilliseconds(350) };
    private bool settingsOpen;

    public MainWindow()
    {
        InitializeComponent();
        PositionAtTop();
        hoverOpenTimer.Tick += OnHoverOpen;
        hoverCloseTimer.Tick += OnHoverClose;
    }

    private bool DetailsExpanded => DetailsPanel.Visibility == Visibility.Visible;

    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        hoverCloseTimer.Stop();
        if (!DetailsExpanded)
        {
            hoverOpenTimer.Start();
        }
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        hoverOpenTimer.Stop();
        ScheduleHoverClose();
    }

    protected override void OnClosed(EventArgs e)
    {
        hoverOpenTimer.Stop();
        hoverCloseTimer.Stop();
        hoverOpenTimer.Tick -= OnHoverOpen;
        hoverCloseTimer.Tick -= OnHoverClose;
        base.OnClosed(e);
    }

    private void OnHoverOpen(object? sender, EventArgs e)
    {
        hoverOpenTimer.Stop();
        if (IsMouseOver)
        {
            SetDetailsExpanded(true);
        }
    }

    private void OnHoverClose(object? sender, EventArgs e)
    {
        hoverCloseTimer.Stop();
        if (!IsMouseOver && PinButton.IsChecked != true && !settingsOpen)
        {
            SetDetailsExpanded(false);
        }
    }

    private void ScheduleHoverClose()
    {
        if (DetailsExpanded && PinButton.IsChecked != true && !settingsOpen)
        {
            hoverCloseTimer.Stop();
            hoverCloseTimer.Start();
        }
    }

    private void ToggleDetails(object sender, RoutedEventArgs e)
    {
        hoverOpenTimer.Stop();
        hoverCloseTimer.Stop();

        if (!DetailsExpanded || PinButton.IsChecked != true)
        {
            SetDetailsExpanded(!DetailsExpanded);
        }
    }

    private void SetDetailsExpanded(bool expand)
    {
        if (expand == DetailsExpanded)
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
        hoverCloseTimer.Stop();
        settingsOpen = true;
        try
        {
            dialog.ShowDialog();
        }
        finally
        {
            settingsOpen = false;
            if (!IsMouseOver)
            {
                ScheduleHoverClose();
            }
        }
    }

    private void PositionAtTop()
    {
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Left + (workArea.Width - Width) / 2;
        Top = workArea.Top + 8;
    }
}
