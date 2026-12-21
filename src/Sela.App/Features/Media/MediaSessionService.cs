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

internal sealed record MediaSource(long Id, string Label, string ApplicationId = "");

internal sealed record MediaState(MediaAvailability Availability, IReadOnlyList<MediaSource> Sources, long PreferredId, MediaSource? Active)
{
    internal static MediaState Empty(MediaAvailability availability) => new(availability, [], 0, null);
}

internal sealed class MediaSessionService
{
    private readonly Channel<bool> changes = Channel.CreateBounded<bool>(new BoundedChannelOptions(1)
    {
        SingleReader = true,
        FullMode = BoundedChannelFullMode.DropWrite
    });
    private MediaState state = MediaState.Empty(MediaAvailability.Connecting);
    private long preferredId;

    internal MediaState State => Volatile.Read(ref state);

    internal void SelectSource(long id)
    {
        if (id == 0 || State.Sources.Any(source => source.Id == id))
        {
            Interlocked.Exchange(ref preferredId, id);
            changes.Writer.TryWrite(true);
        }
    }

    internal async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            var manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync()
                .AsTask(cancellationToken).ConfigureAwait(false);
            await ObserveAsync(manager, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception error) when (IsMediaAccessError(error))
        {
            SetUnavailable(error);
        }
    }

    private async Task ObserveAsync(GlobalSystemMediaTransportControlsSessionManager manager, CancellationToken cancellationToken)
    {
        var known = new Dictionary<(string AppId, int Occurrence), MediaSource>();
        long nextId = 0;

        void OnSessionsChanged(GlobalSystemMediaTransportControlsSessionManager sender, SessionsChangedEventArgs args) =>
            changes.Writer.TryWrite(true);
        void OnCurrentSessionChanged(GlobalSystemMediaTransportControlsSessionManager sender, CurrentSessionChangedEventArgs args) =>
            changes.Writer.TryWrite(true);

        manager.SessionsChanged += OnSessionsChanged;
        try
        {
            manager.CurrentSessionChanged += OnCurrentSessionChanged;
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    try
                    {
                        var sessions = manager.GetSessions();
                        var occurrences = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                        var live = new Dictionary<(string AppId, int Occurrence), MediaSource>();
                        var sources = new MediaSource[sessions.Count];
                        for (var index = 0; index < sessions.Count; index++)
                        {
                            var appId = sessions[index].SourceAppUserModelId;
                            var occurrence = occurrences.GetValueOrDefault(appId) + 1;
                            occurrences[appId] = occurrence;
                            var key = (appId, occurrence);
                            if (!known.TryGetValue(key, out var source))
                            {
                                var label = string.IsNullOrWhiteSpace(appId) ? "Pemutar Windows" : appId;
                                if (occurrence > 1)
                                {
                                    label += $" ({occurrence})";
                                }

                                source = new MediaSource(++nextId, label, appId);
                            }

                            live.Add(key, source);
                            sources[index] = source;
                        }

                        known = live;
                        var requested = Interlocked.Read(ref preferredId);
                        var selected = sources.FirstOrDefault(source => source.Id == requested);
                        if (selected is null && requested != 0)
                        {
                            Interlocked.CompareExchange(ref preferredId, 0, requested);
                        }

                        var current = manager.GetCurrentSession();
                        var currentIndex = current is null ? -1 : Array.FindIndex(sessions.ToArray(), session => session.Equals(current));
                        var currentSource = currentIndex >= 0 ? sources[currentIndex] : sources.FirstOrDefault(source =>
                            string.Equals(source.ApplicationId, current?.SourceAppUserModelId, StringComparison.OrdinalIgnoreCase));
                        var active = selected ?? currentSource ?? sources.FirstOrDefault();
                        Volatile.Write(ref state, new MediaState(
                            sources.Length == 0 ? MediaAvailability.NoSessions : MediaAvailability.Available,
                            Array.AsReadOnly(sources), selected?.Id ?? 0, active));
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
                manager.CurrentSessionChanged -= OnCurrentSessionChanged;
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
        Volatile.Write(ref state, MediaState.Empty(MediaAvailability.Unavailable));
        Trace.TraceWarning("Windows media sessions are unavailable: {0}", error.Message);
    }
}
