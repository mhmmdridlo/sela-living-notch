using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Channels;
using Windows.Media.Control;

namespace Sela.App.Features.Media;

internal enum MediaAvailability
{
    Connecting,
    NoSessions,
    Available,
    Unavailable
}

internal sealed class MediaSessionService
{
    private int availability;

    internal MediaAvailability Availability => (MediaAvailability)Volatile.Read(ref availability);

    internal async Task RunAsync(CancellationToken cancellationToken)
    {
        GlobalSystemMediaTransportControlsSessionManager manager;
        try
        {
            manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync()
                .AsTask(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception error) when (IsMediaAccessError(error))
        {
            SetUnavailable(error);
            return;
        }

        var changes = Channel.CreateBounded<bool>(new BoundedChannelOptions(1)
        {
            SingleReader = true,
            FullMode = BoundedChannelFullMode.DropWrite
        });

        void OnSessionsChanged(GlobalSystemMediaTransportControlsSessionManager sender, SessionsChangedEventArgs args) =>
            changes.Writer.TryWrite(true);

        manager.SessionsChanged += OnSessionsChanged;
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    var state = manager.GetSessions().Count == 0
                        ? MediaAvailability.NoSessions
                        : MediaAvailability.Available;
                    Volatile.Write(ref availability, (int)state);
                }
                catch (Exception error) when (IsMediaAccessError(error))
                {
                    SetUnavailable(error);
                }

                await changes.Reader.ReadAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            manager.SessionsChanged -= OnSessionsChanged;
        }
    }

    private static bool IsMediaAccessError(Exception error) =>
        error is COMException or UnauthorizedAccessException or InvalidOperationException;

    private void SetUnavailable(Exception error)
    {
        Volatile.Write(ref availability, (int)MediaAvailability.Unavailable);
        Trace.TraceWarning("Windows media sessions are unavailable: {0}", error.Message);
    }
}
