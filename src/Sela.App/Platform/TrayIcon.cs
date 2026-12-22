using System.Drawing;
using System.Windows.Forms;

namespace Sela.App.Platform;

internal sealed class TrayIcon : IDisposable
{
    private readonly ContextMenuStrip menu = new();
    private readonly NotifyIcon icon;
    private readonly TrayReminderQueue reminders;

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
        reminders = new TrayReminderQueue((title, message) => icon.ShowBalloonTip(4000, title, message, ToolTipIcon.Info));
        icon.BalloonTipClosed += OnBalloonTipClosed;
    }

    internal void ShowReminder(string title, string message) =>
        reminders.Enqueue(title, message);

    private void OnBalloonTipClosed(object? sender, EventArgs e) => reminders.CompleteCurrent();

    public void Dispose()
    {
        icon.BalloonTipClosed -= OnBalloonTipClosed;
        reminders.Dispose();
        icon.Visible = false;
        icon.Dispose();
        menu.Dispose();
    }
}
