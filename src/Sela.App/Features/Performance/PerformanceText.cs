using System.Windows.Automation;
using System.Windows.Controls;

namespace Sela.App.Features.Performance;

internal static class PerformanceText
{
    internal static void Update(TextBlock target, string metric, MetricReading reading, string? detail = null)
    {
        var percent = reading.Percent is double value ? $"{value / 100:P0}" : "\u2014";
        var description = reading.Status switch
        {
            MetricStatus.WarmingUp => "Menyiapkan pembacaan",
            MetricStatus.Failed => "Pembacaan gagal",
            MetricStatus.Available => detail is null ? percent : $"{percent}, {detail}",
            _ => "Belum tersedia"
        };

        target.Text = detail ?? percent;
        target.ToolTip = description;
        AutomationProperties.SetName(target, $"{metric}: {description}");
    }
}
