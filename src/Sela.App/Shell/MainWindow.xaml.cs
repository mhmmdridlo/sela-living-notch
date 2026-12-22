using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Sela.App.Features.Performance;
using Sela.App.Platform;

namespace Sela.App.Shell;

public partial class MainWindow : Window
{
    private const int WmDisplayChange = 0x007E;
    private const int WmSettingChange = 0x001A;
    private const double CompactWidth = 120;
    private const double CompactHeight = 16;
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
        MediaDetails.Update(app.Media);
        TodoDetails.Update(app.Todos);
        ShelfDetails.Update(app.Shelf);
        if (PrayerDetails.IsVisible)
        {
            PrayerDetails.Update(app.Prayer.Read(app.Settings.Prayer, DateTimeOffset.UtcNow));
        }
        if (app.Pomodoro is { } pomodoro)
        {
            FocusDetails.Update(pomodoro);
        }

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

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if (!IsMouseOver)
        {
            ScheduleHoverClose();
        }
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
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
        if (!IsMouseOver && !DetailsPanel.IsKeyboardFocusWithin && PinButton.IsChecked != true && !settingsOpen)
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

        if (!DetailsExpanded || openedByHover)
        {
            openedByHover = false;
            SetDetailsExpanded(true);
            UpdateLayout();
            ((TabItem)Pages.SelectedItem).Focus();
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
        }

        SummaryButton.Visibility = expand ? Visibility.Collapsed : Visibility.Visible;
        DetailsPanel.Visibility = expand ? Visibility.Visible : Visibility.Collapsed;
        if (expand && displayedFrame is { } frame)
        {
            PerformanceDetails.Update(frame);
        }

        PositionAtTop();
    }

    private void OnPreviousPage(object sender, RoutedEventArgs e) => ChangePage(-1);

    private void OnNextPage(object sender, RoutedEventArgs e) => ChangePage(1);

    private void ChangePage(int offset)
    {
        Pages.SelectedIndex = (Pages.SelectedIndex + offset + Pages.Items.Count) % Pages.Items.Count;
    }

    private void OnPinChanged(object sender, RoutedEventArgs e)
    {
        var button = (ToggleButton)sender;
        var pinned = button.IsChecked == true;
        var label = pinned ? "Lepas sematan" : "Sematkan";
        button.ToolTip = label;
        System.Windows.Automation.AutomationProperties.SetName(button, label);
        button.Foreground = pinned ? (System.Windows.Media.Brush)FindResource("SelaAccent") : Foreground;
        hoverCloseTimer.Stop();

        if (!pinned)
        {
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
        var width = DetailsExpanded ? ExpandedWidth : CompactWidth;
        var height = DetailsExpanded ? ExpandedHeight : CompactHeight;
        var window = new WindowInteropHelper(this).Handle;
        if (window != 0)
        {
            var overlay = ((App)Application.Current).Settings.Overlay;
            var viewport = MonitorService.Position(window, overlay.MonitorId, overlay.HorizontalPosition, ExpandedWidth, width);
            if (viewport is { } size)
            {
                MaxWidth = size.Width;
                MaxHeight = size.Height;
            }
        }

        Width = width;
        Height = height;
    }
}
