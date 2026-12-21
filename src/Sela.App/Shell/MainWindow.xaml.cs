using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Sela.App.Features.Media;
using Sela.App.Features.Performance;
using Sela.App.Platform;

namespace Sela.App.Shell;

public partial class MainWindow : Window
{
    private const int WmDisplayChange = 0x007E;
    private const int WmSettingChange = 0x001A;
    private const double CompactWidth = 340;
    private const double CompactHeight = 36;
    private const double ExpandedWidth = 440;
    private const double ExpandedHeight = 250;

    private readonly DispatcherTimer hoverOpenTimer = new() { Interval = TimeSpan.FromMilliseconds(180) };
    private readonly DispatcherTimer hoverCloseTimer = new() { Interval = TimeSpan.FromMilliseconds(350) };
    private readonly DispatcherTimer overlayRefresh = new(DispatcherPriority.Background)
    {
        Interval = TimeSpan.FromMilliseconds(250)
    };
    private PerformanceFrame? displayedFrame;
    private HwndSource? windowSource;
    private DispatcherOperation? pendingPosition;
    private bool settingsOpen;
    private bool openedByHover;
    private bool keepOpenForKeyboard;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => PositionAtTop();
        DpiChanged += OnWindowDpiChanged;
        IsVisibleChanged += OnVisibilityChanged;
        overlayRefresh.Tick += OnOverlayTick;
        hoverOpenTimer.Tick += OnHoverOpen;
        hoverCloseTimer.Tick += OnHoverClose;
    }

    private bool DetailsExpanded => DetailsPanel.Visibility == Visibility.Visible;

    private void OnVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible)
        {
            UpdateOverlay();
            overlayRefresh.Start();
        }
        else
        {
            overlayRefresh.Stop();
        }
    }

    private void OnOverlayTick(object? sender, EventArgs e) => UpdateOverlay();

    private void UpdateOverlay()
    {
        var app = (App)Application.Current;
        MediaStatus.Text = app.Media.Availability switch
        {
            MediaAvailability.NoSessions => "Belum ada sesi media. Putar media dari pemutar yang terhubung ke Windows.",
            MediaAvailability.Available => "Pemutar media terdeteksi.",
            MediaAvailability.Unavailable => "Sesi media Windows tidak tersedia.",
            _ => "Menghubungkan sesi media Windows\u2026"
        };

        UpdatePerformance();
    }

    private void UpdatePerformance()
    {
        var frame = ((App)Application.Current).Performance?.Latest;
        if (frame is null || ReferenceEquals(frame, displayedFrame))
        {
            return;
        }

        displayedFrame = frame;
        PerformanceText.Update(CpuValue, "CPU", frame.Latest.Cpu);
        PerformanceText.Update(GpuValue, "GPU", frame.Latest.Gpu);
        PerformanceText.Update(RamValue, "RAM", frame.Latest.Ram.Utilization);
        if (DetailsExpanded)
        {
            PerformanceDetails.Update(frame);
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        windowSource = PresentationSource.FromVisual(this) as HwndSource;
        windowSource?.AddHook(OnDisplayConfigurationMessage);
    }

    private nint OnDisplayConfigurationMessage(nint window, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message is WmDisplayChange or WmSettingChange)
        {
            QueuePositionUpdate();
        }

        return 0;
    }

    private void OnWindowDpiChanged(object sender, DpiChangedEventArgs e) => QueuePositionUpdate();

    private void QueuePositionUpdate()
    {
        if (pendingPosition?.Status == DispatcherOperationStatus.Pending)
        {
            return;
        }

        pendingPosition = Dispatcher.InvokeAsync(() =>
        {
            pendingPosition = null;
            if (IsVisible)
            {
                PositionAtTop();
            }
        }, DispatcherPriority.Background);
    }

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

    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        if (!IsMouseOver)
        {
            ScheduleHoverClose();
        }
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (DetailsExpanded)
        {
            keepOpenForKeyboard = true;
        }

        if (e.Key == Key.Escape && DetailsExpanded && PinButton.IsChecked != true)
        {
            CloseDetailsAndFocusSummary();
            e.Handled = true;
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        hoverOpenTimer.Stop();
        hoverCloseTimer.Stop();
        hoverOpenTimer.Tick -= OnHoverOpen;
        hoverCloseTimer.Tick -= OnHoverClose;
        DpiChanged -= OnWindowDpiChanged;
        IsVisibleChanged -= OnVisibilityChanged;
        overlayRefresh.Stop();
        overlayRefresh.Tick -= OnOverlayTick;
        windowSource?.RemoveHook(OnDisplayConfigurationMessage);
        pendingPosition?.Abort();
        base.OnClosed(e);
    }

    private void OnHoverOpen(object? sender, EventArgs e)
    {
        hoverOpenTimer.Stop();
        if (IsMouseOver)
        {
            openedByHover = true;
            SetDetailsExpanded(true);
        }
    }

    private void OnHoverClose(object? sender, EventArgs e)
    {
        hoverCloseTimer.Stop();
        if (!IsMouseOver && !(keepOpenForKeyboard && IsKeyboardFocusWithin) && PinButton.IsChecked != true && !settingsOpen)
        {
            if (DetailsPanel.IsKeyboardFocusWithin)
            {
                CloseDetailsAndFocusSummary();
            }
            else
            {
                SetDetailsExpanded(false);
            }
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

        if (!DetailsExpanded || openedByHover)
        {
            openedByHover = false;
            keepOpenForKeyboard = true;
            SetDetailsExpanded(true);
            Keyboard.Focus(SummaryButton);
        }
        else if (PinButton.IsChecked != true)
        {
            CloseDetailsAndFocusSummary();
        }
    }

    private void CloseDetailsAndFocusSummary()
    {
        hoverOpenTimer.Stop();
        hoverCloseTimer.Stop();
        SetDetailsExpanded(false);
        Keyboard.Focus(SummaryButton);
    }

    private void SetDetailsExpanded(bool expand)
    {
        if (expand == DetailsExpanded)
        {
            return;
        }

        if (!expand)
        {
            openedByHover = false;
            keepOpenForKeyboard = false;
        }

        DetailsPanel.Visibility = expand ? Visibility.Visible : Visibility.Collapsed;
        if (expand && displayedFrame is { } frame)
        {
            PerformanceDetails.Update(frame);
        }

        Width = expand ? ExpandedWidth : CompactWidth;
        Height = expand ? ExpandedHeight : CompactHeight;
        AutomationProperties.SetName(SummaryButton, expand ? "Tutup panel detail" : "Buka panel detail");
        PositionAtTop();
    }

    private void OnPinChanged(object sender, RoutedEventArgs e)
    {
        var button = (ToggleButton)sender;
        var pinned = button.IsChecked == true;
        button.Content = pinned ? "Lepas sematan" : "Sematkan";
        hoverCloseTimer.Stop();

        if (!pinned)
        {
            keepOpenForKeyboard = false;
            if (!IsMouseOver)
            {
                ScheduleHoverClose();
            }
        }
    }

    internal void ToggleOverlayVisibility()
    {
        if (settingsOpen)
        {
            return;
        }

        if (IsVisible)
        {
            hoverOpenTimer.Stop();
            hoverCloseTimer.Stop();
            Hide();
        }
        else
        {
            PositionAtTop();
            Show();
        }
    }

    private void OpenSettings(object sender, RoutedEventArgs e) => ShowSettings();

    internal void ShowSettings()
    {
        if (settingsOpen)
        {
            return;
        }

        var app = (App)Application.Current;
        var dialog = new SettingsWindow(app.Settings, app.SaveSettingsAsync);
        if (IsVisible)
        {
            dialog.Owner = this;
        }
        else
        {
            dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            dialog.ShowInTaskbar = true;
        }
        hoverCloseTimer.Stop();
        settingsOpen = true;
        try
        {
            if (dialog.ShowDialog() == true && dialog.SavedSettings is { } saved)
            {
                app.ApplySettings(saved);
                PositionAtTop();
            }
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
        var window = new WindowInteropHelper(this).Handle;
        if (window != 0)
        {
            var overlay = ((App)Application.Current).Settings.Overlay;
            MonitorService.Position(window, overlay.MonitorId, overlay.HorizontalPosition, Width);
        }
    }
}
