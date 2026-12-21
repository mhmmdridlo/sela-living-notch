using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Channels;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;

namespace Sela.App.Features.Media;

internal enum MediaAvailability
{
    Connecting,
    NoSessions,
    Available,
    Unavailable
}

internal sealed record MediaSource(long Id, string Label, string ApplicationId = "");

internal enum MediaCommand { PlayPause, Previous, Next }

[Flags]
internal enum MediaActions { None = 0, PlayPause = 1, Previous = 2, Next = 4 }

internal sealed record MediaDetails(string Title, string Artist, byte[]? Artwork,
    GlobalSystemMediaTransportControlsSessionPlaybackStatus? Playback, MediaActions Actions);

internal sealed record MediaState(MediaAvailability Availability, IReadOnlyList<MediaSource> Sources,
    long PreferredId, MediaSource? Active, MediaDetails? Details = null, Session? Target = null, long Generation = 0)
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
    private long sourceGeneration;
    private readonly object commandGate = new();
    private Task<bool>? pendingCommand;
    private CancellationToken shutdownToken;
    private bool acceptingCommands;

    internal MediaState State => Volatile.Read(ref state);

    internal void SelectSource(long id)
    {
        if (id == 0 || State.Sources.Any(source => source.Id == id))
        {
            Interlocked.Exchange(ref preferredId, id);
            SignalSourceChange();
        }
    }

    private void SignalSourceChange()
    {
        Interlocked.Increment(ref sourceGeneration);
        changes.Writer.TryWrite(true);
    }

    internal async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            var manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync()
                .AsTask(cancellationToken).ConfigureAwait(false);
            lock (commandGate)
            {
                shutdownToken = cancellationToken;
                acceptingCommands = true;
            }

            await ObserveAsync(manager, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception error) when (IsMediaAccessError(error))
        {
            SetUnavailable(error);
        }
        finally
        {
            Task<bool>? command;
            lock (commandGate)
            {
                acceptingCommands = false;
                command = pendingCommand;
            }

            if (command is not null)
            {
                await command.ConfigureAwait(false);
            }

            Volatile.Write(ref state, MediaState.Empty(MediaAvailability.Unavailable));
        }
    }

    private async Task ObserveAsync(GlobalSystemMediaTransportControlsSessionManager manager, CancellationToken cancellationToken)
    {
        var known = new Dictionary<(string AppId, int Occurrence), MediaSource>();
        long nextId = 0;
        Session? observed = null;

        void OnSessionsChanged(GlobalSystemMediaTransportControlsSessionManager sender, SessionsChangedEventArgs args) => SignalSourceChange();
        void OnCurrentSessionChanged(GlobalSystemMediaTransportControlsSessionManager sender, CurrentSessionChangedEventArgs args)
        {
            if (Interlocked.Read(ref preferredId) == 0)
            {
                SignalSourceChange();
            }
        }

        void OnMediaPropertiesChanged(Session sender, MediaPropertiesChangedEventArgs args) =>
            changes.Writer.TryWrite(true);
        void OnPlaybackInfoChanged(Session sender, PlaybackInfoChangedEventArgs args) =>
            changes.Writer.TryWrite(true);

        void ObserveSession(Session? session)
        {
            if (Equals(session, observed))
            {
                return;
            }

            if (observed is not null)
            {
                observed.MediaPropertiesChanged -= OnMediaPropertiesChanged;
                observed.PlaybackInfoChanged -= OnPlaybackInfoChanged;
            }

            observed = session;
            if (observed is not null)
            {
                observed.MediaPropertiesChanged += OnMediaPropertiesChanged;
                observed.PlaybackInfoChanged += OnPlaybackInfoChanged;
            }
        }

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
                        var generation = Interlocked.Read(ref sourceGeneration);
                        var sessions = manager.GetSessions();
                        var counts = sessions.GroupBy(session => session.SourceAppUserModelId)
                            .ToDictionary(group => group.Key, group => group.Count());
                        var oldCounts = known.Keys.GroupBy(key => key.AppId)
                            .ToDictionary(group => group.Key, group => group.Count());
                        var occurrences = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                        var live = new Dictionary<(string AppId, int Occurrence), MediaSource>();
                        var sources = new MediaSource[sessions.Count];
                        for (var index = 0; index < sessions.Count; index++)
                        {
                            var appId = sessions[index].SourceAppUserModelId;
                            var occurrence = occurrences.GetValueOrDefault(appId) + 1;
                            occurrences[appId] = occurrence;
                            var key = (appId, occurrence);
                            var previousCount = oldCounts.GetValueOrDefault(appId);
                            // Duplicate app IDs lack a public session ID. Do not carry a manual selection
                            // over to another instance when the duplicate group changes size.
                            var groupChanged = previousCount != counts[appId] && Math.Max(previousCount, counts[appId]) > 1;
                            if (groupChanged || !known.TryGetValue(key, out var source))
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
                        var activeIndex = Array.IndexOf(sources, active);
                        var session = selected is null && currentSource is not null && current is not null
                            ? current : activeIndex >= 0 ? sessions[activeIndex] : null;
                        ObserveSession(session);
                        var next = new MediaState(
                            sources.Length == 0 ? MediaAvailability.NoSessions : MediaAvailability.Available,
                            Array.AsReadOnly(sources), selected?.Id ?? 0, active, Generation: generation);

                        if (generation != Interlocked.Read(ref sourceGeneration))
                        {
                            continue;
                        }

                        if (State.Active?.Id != active?.Id)
                        {
                            // Remove old metadata and disable its commands before reading the replacement.
                            Volatile.Write(ref state, next);
                        }

                        var details = session is null
                            ? null : await ReadDetailsAsync(session, cancellationToken).ConfigureAwait(false);
                        if (generation == Interlocked.Read(ref sourceGeneration))
                        {
                            Volatile.Write(ref state, next with { Details = details, Target = session });
                        }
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
                ObserveSession(null);
            }
        }
        finally
        {
            manager.SessionsChanged -= OnSessionsChanged;
        }
    }

    private static async Task<MediaDetails> ReadDetailsAsync(Session session, CancellationToken cancellationToken)
    {
        var playback = session.GetPlaybackInfo();
        GlobalSystemMediaTransportControlsSessionMediaProperties? properties;
        try
        {
            properties = await session.TryGetMediaPropertiesAsync().AsTask(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception error) when (IsMediaAccessError(error))
        {
            Trace.TraceWarning("Could not read media metadata: {0}", error.Message);
            properties = null;
        }
        byte[]? artwork = null;
        if (properties?.Thumbnail is { } thumbnail)
        {
            try
            {
                using var stream = await thumbnail.OpenReadAsync().AsTask(cancellationToken).ConfigureAwait(false);
                if (stream.Size is > 0 and <= 2 * 1024 * 1024)
                {
                    using var reader = new DataReader(stream);
                    var size = (uint)stream.Size;
                    if (await reader.LoadAsync(size).AsTask(cancellationToken).ConfigureAwait(false) == size)
                    {
                        artwork = new byte[size];
                        reader.ReadBytes(artwork);
                    }
                }
            }
            catch (Exception error) when (IsMediaAccessError(error) || error is System.IO.IOException)
            {
                Trace.TraceWarning("Could not read media artwork: {0}", error.Message);
            }
        }

        return new MediaDetails(properties?.Title ?? "", properties?.Artist ?? "", artwork, playback?.PlaybackStatus, GetActions(playback));
    }

    internal Task<bool> ExecuteAsync(long sourceId, MediaCommand command)
    {
        lock (commandGate)
        {
            if (!acceptingCommands || shutdownToken.IsCancellationRequested || pendingCommand is { IsCompleted: false })
            {
                return Task.FromResult(false);
            }

            return pendingCommand = ExecuteCommandAsync(sourceId, command, shutdownToken);
        }
    }

    private async Task<bool> ExecuteCommandAsync(long sourceId, MediaCommand command, CancellationToken cancellationToken)
    {
        var current = State;
        if (current.Active?.Id != sourceId || current.Target is not { } session ||
            current.PreferredId != Interlocked.Read(ref preferredId) || current.Generation != Interlocked.Read(ref sourceGeneration))
        {
            return false;
        }

        try
        {
            var playback = session.GetPlaybackInfo();
            var actions = GetActions(playback);
            if (!actions.HasFlag(command switch
                {
                    MediaCommand.PlayPause => MediaActions.PlayPause,
                    MediaCommand.Previous => MediaActions.Previous,
                    MediaCommand.Next => MediaActions.Next,
                    _ => throw new ArgumentOutOfRangeException(nameof(command))
                }))
            {
                return false;
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(4));
            var operation = command switch
            {
                MediaCommand.Previous => session.TrySkipPreviousAsync(),
                MediaCommand.Next => session.TrySkipNextAsync(),
                _ when playback?.Controls.IsPlayPauseToggleEnabled == true => session.TryTogglePlayPauseAsync(),
                _ when playback?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing => session.TryPauseAsync(),
                _ => session.TryPlayAsync()
            };
            return await operation.AsTask(timeout.Token).ConfigureAwait(false);
        }
        catch (Exception error) when (IsMediaAccessError(error) || error is OperationCanceledException)
        {
            Trace.TraceWarning("Media playback command failed: {0}", error.Message);
            return false;
        }
        finally
        {
            changes.Writer.TryWrite(true);
        }
    }

    private static MediaActions GetActions(GlobalSystemMediaTransportControlsSessionPlaybackInfo? playback)
    {
        if (playback?.Controls is not { } controls)
        {
            return MediaActions.None;
        }

        var playing = playback.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
        var actions = controls.IsPlayPauseToggleEnabled || (playing ? controls.IsPauseEnabled : controls.IsPlayEnabled)
            ? MediaActions.PlayPause : MediaActions.None;
        if (controls.IsPreviousEnabled) actions |= MediaActions.Previous;
        if (controls.IsNextEnabled) actions |= MediaActions.Next;
        return actions;
    }

    private static bool IsMediaAccessError(Exception error) =>
        error is COMException or UnauthorizedAccessException or InvalidOperationException;

    private void SetUnavailable(Exception error)
    {
        Volatile.Write(ref state, MediaState.Empty(MediaAvailability.Unavailable));
        Trace.TraceWarning("Windows media sessions are unavailable: {0}", error.Message);
    }
}
