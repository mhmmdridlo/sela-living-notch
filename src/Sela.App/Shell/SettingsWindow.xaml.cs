using System.Windows;
using Sela.App.Storage;

namespace Sela.App.Shell;

public partial class SettingsWindow : Window
{
    internal SettingsWindow(SelaSettings settings)
    {
        InitializeComponent();
        MonitorText.Text = $"Monitor: {settings.Overlay.MonitorId ?? "Utama"}";
        PositionText.Text = $"Posisi horizontal: {settings.Overlay.HorizontalPosition:P0}";
        GpuText.Text = $"GPU: {settings.Performance.GpuAdapterId ?? "Otomatis"}";
    }
}
