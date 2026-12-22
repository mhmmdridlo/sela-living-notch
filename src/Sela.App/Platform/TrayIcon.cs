using System.Drawing;
using System.Windows.Forms;

namespace Sela.App.Platform;

internal sealed class TrayIcon : IDisposable
{
    private readonly ContextMenuStrip menu = new();
    private readonly NotifyIcon icon;

    internal TrayIcon(Func<bool> isOverlayVisible, Action toggleOverlay, Action openSettings, Func<Task> exit)
    {
        var toggleItem = new ToolStripMenuItem("Sembunyikan");
        toggleItem.Click += (_, _) => toggleOverlay();
        menu.Opening += (_, _) => toggleItem.Text = isOverlayVisible() ? "Sembunyikan" : "Tampilkan";
        menu.Items.Add(toggleItem);
        menu.Items.Add("Pengaturan", null, (_, _) => openSettings());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Keluar", null, async (_, _) => await exit());

        icon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Sela",
            ContextMenuStrip = menu,
            Visible = true
        };
    }

    internal void ShowReminder(string title, string message) =>
        icon.ShowBalloonTip(4000, title, message, ToolTipIcon.Info);

    public void Dispose()
    {
        icon.Visible = false;
        icon.Dispose();
        menu.Dispose();
    }
}
