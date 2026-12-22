using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Windows.Media.Control;
using System.Windows.Controls;

namespace Sela.App.Features.Media;

public partial class MediaPanel : UserControl
{
    private MediaSessionService? service;
    private MediaState? displayed;
    private bool refreshing;
    private bool commandPending;
    private long? rejectedSource;

    public MediaPanel()
    {
        InitializeComponent();
    }

    internal void Update(MediaSessionService media)
    {
        service = media;
        var state = media.State;
        if (ReferenceEquals(state, displayed))
        {
            return;
        }

        refreshing = true;
        try
        {
            if (displayed is null || !displayed.Sources.SequenceEqual(state.Sources))
            {
                SourcePicker.ItemsSource = state.Sources.Prepend(new MediaSource(0, "Otomatis")).ToArray();
            }

            SourcePicker.SelectedValue = state.PreferredId;
            SourceRow.Visibility = state.Sources.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
            StatusText.Text = state.Availability switch
            {
                MediaAvailability.NoSessions => "Belum ada sesi media. Putar media dari pemutar yang terhubung ke Windows.",
                MediaAvailability.Available => $"Sumber aktif: {state.Active?.Label}",
                MediaAvailability.Unavailable => "Sesi media Windows tidak tersedia.",
                _ => "Menghubungkan sesi media Windows\u2026"
            };
            if (displayed?.Active?.Id != state.Active?.Id) rejectedSource = null;
            UpdateTrack(state.Details);
            UpdateControls(state);
            displayed = state;
        }
        finally
        {
            refreshing = false;
        }
    }

    private void UpdateTrack(MediaDetails? details)
    {
        TrackPanel.Visibility = details is null ? Visibility.Collapsed : Visibility.Visible;
        TrackTitle.Visibility = TrackPanel.Visibility;
        TrackTitle.Text = string.IsNullOrWhiteSpace(details?.Title) ? "Judul tidak tersedia" : details.Title;
        TrackArtist.Text = details?.Artist ?? "";
        TrackArtist.Visibility = string.IsNullOrWhiteSpace(TrackArtist.Text) ? Visibility.Collapsed : Visibility.Visible;
        PlaybackText.Text = details?.Playback switch
        {
            GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing => "Sedang diputar",
            GlobalSystemMediaTransportControlsSessionPlaybackStatus.Paused => "Dijeda",
            GlobalSystemMediaTransportControlsSessionPlaybackStatus.Stopped => "Berhenti",
            _ => ""
        };
        if (displayed?.Details?.Artwork is not { } oldArtwork || details?.Artwork is not { } newArtwork ||
            !oldArtwork.AsSpan().SequenceEqual(newArtwork))
        {
            Artwork.Source = DecodeArtwork(details?.Artwork);
        }

        Artwork.Visibility = Artwork.Source is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private static BitmapImage? DecodeArtwork(byte[]? data)
    {
        if (data is null)
        {
            return null;
        }

        try
        {
            using var stream = new MemoryStream(data, writable: false);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = 96;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception error) when (error is IOException or NotSupportedException or ArgumentException
            or System.Runtime.InteropServices.COMException)
        {
            return null;
        }
    }

    private void UpdateControls(MediaState state)
    {
        var details = state.Details;
        var actions = details?.Actions ?? MediaActions.None;
        PlaybackControls.Visibility = state.Active is null ? Visibility.Collapsed : Visibility.Visible;
        PreviousButton.IsEnabled = !commandPending && actions.HasFlag(MediaActions.Previous);
        PlayPauseButton.IsEnabled = !commandPending && actions.HasFlag(MediaActions.PlayPause);
        NextButton.IsEnabled = !commandPending && actions.HasFlag(MediaActions.Next);
        var isPlaying = details?.Playback == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
        var label = isPlaying ? "Jeda" : "Putar";
        PlayPauseButton.Content = isPlaying ? "\uE769" : "\uE768";
        PlayPauseButton.ToolTip = label;
        System.Windows.Automation.AutomationProperties.SetName(PlayPauseButton, label);
        if (rejectedSource is long id && state.Active?.Id == id)
        {
            PlaybackText.Text = "Perintah tidak dapat dijalankan.";
        }
    }

    private async void OnPrevious(object sender, RoutedEventArgs e) => await ExecuteAsync(MediaCommand.Previous);

    private async void OnPlayPause(object sender, RoutedEventArgs e) => await ExecuteAsync(MediaCommand.PlayPause);

    private async void OnNext(object sender, RoutedEventArgs e) => await ExecuteAsync(MediaCommand.Next);

    private async Task ExecuteAsync(MediaCommand command)
    {
        if (commandPending || service is null || displayed?.Active is not { } active)
        {
            return;
        }

        commandPending = true;
        rejectedSource = null;
        UpdateTrack(displayed.Details);
        UpdateControls(displayed);
        try
        {
            if (!await service.ExecuteAsync(active.Id, command))
            {
                rejectedSource = active.Id;
            }
        }
        finally
        {
            commandPending = false;
            if (displayed is not null)
            {
                UpdateControls(displayed);
            }
        }
    }

    private void OnSourceChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!refreshing && SourcePicker.SelectedValue is long id)
        {
            service?.SelectSource(id);
        }
    }
}
