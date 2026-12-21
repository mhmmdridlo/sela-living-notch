using System.Windows.Controls;

namespace Sela.App.Features.Performance;

public partial class PerformancePanel : UserControl
{
    public PerformancePanel()
    {
        InitializeComponent();
    }

    internal void Update(PerformanceFrame frame)
    {
        var latest = frame.Latest;
        PerformanceText.Update(CpuReading, "CPU", latest.Cpu);
        PerformanceText.Update(GpuReading, "GPU", latest.Gpu);
        var ramText = latest.Ram.UsedGiB is double used && latest.Ram.TotalGiB is double total
            ? $"{used:F1} / {total:F1} GiB"
            : null;
        PerformanceText.Update(RamReading, "RAM", latest.Ram.Utilization, ramText);
        CpuChart.Update(frame, static sample => sample.Cpu);
        GpuChart.Update(frame, static sample => sample.Gpu);
        RamChart.Update(frame, static sample => sample.Ram.Utilization);
    }
}
