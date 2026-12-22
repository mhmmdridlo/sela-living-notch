using System.Diagnostics;
using System.IO;
using System.Windows.Threading;

namespace Sela.App.Features.Todo;

internal sealed class TodoReminder : IDisposable
{
    private readonly TodoList tasks;
    private readonly TimeProvider clock;
    private readonly Action<IReadOnlyList<TodoTask>> notify;
    private readonly DispatcherTimer ticker = new(DispatcherPriority.Background)
    {
        Interval = TimeSpan.FromSeconds(1)
    };

    internal TodoReminder(TodoList tasks, Action<IReadOnlyList<TodoTask>> notify, TimeProvider? clock = null)
    {
        this.tasks = tasks;
        this.notify = notify;
        this.clock = clock ?? TimeProvider.System;
        ticker.Tick += OnTick;
        ticker.Start();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        TodoTask[] due;
        try
        {
            due = tasks.TakeDue(clock.GetLocalNow().DateTime);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning("Could not update Sela task reminders: {0}", error.Message);
            return;
        }

        if (due.Length > 0)
        {
            notify(due);
        }
    }

    public void Dispose()
    {
        ticker.Stop();
        ticker.Tick -= OnTick;
    }
}
