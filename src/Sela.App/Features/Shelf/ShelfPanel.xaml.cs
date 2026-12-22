using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Sela.App.Features.Shelf;

public partial class ShelfPanel : UserControl
{
    private ShelfList? shelf;
    private IReadOnlyList<string>? displayed;
    private ShelfFile[] files = [];
    private bool scanning;
    private readonly DispatcherTimer availabilityTimer = new(DispatcherPriority.Background)
    {
        Interval = TimeSpan.FromSeconds(2)
    };

    public ShelfPanel()
    {
        InitializeComponent();
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
            {
                RefreshAvailability();
                availabilityTimer.Start();
            }
            else
            {
                availabilityTimer.Stop();
            }
        };
        availabilityTimer.Tick += (_, _) => RefreshAvailability();
    }

    internal void Update(ShelfList? list)
    {
        shelf = list;
        if (ReferenceEquals(displayed, list?.Paths) && FileList.ItemsSource is not null)
        {
            return;
        }

        displayed = list?.Paths;
        var existing = files.ToDictionary(file => file.Path, StringComparer.OrdinalIgnoreCase);
        ShowFiles((displayed ?? []).Select(path => existing.GetValueOrDefault(path) ?? new ShelfFile(path, null)).ToArray());
        RefreshAvailability();
        StatusText.Text = list is null ? "Data Shelf tidak dapat dibuka." : "Seret file dari Explorer ke Shelf.";
    }

    private async void RefreshAvailability()
    {
        if (!IsVisible || scanning || displayed is not { Count: > 0 } paths)
        {
            return;
        }

        scanning = true;
        try
        {
            var updated = await Task.Run(() => ShelfFile.Inspect(paths));
            if (IsVisible && ReferenceEquals(displayed, paths))
            {
                ShowFiles(updated);
            }
        }
        finally
        {
            scanning = false;
        }
    }

    private void ShowFiles(ShelfFile[] next)
    {
        if (FileList.ItemsSource is not null && files.SequenceEqual(next))
        {
            return;
        }

        var selected = (FileList.SelectedItem as ShelfFile)?.Path;
        files = next;
        FileList.ItemsSource = files;
        FileList.SelectedItem = files.FirstOrDefault(file => file.Path == selected);
    }

    private void OnFileDragOver(object sender, DragEventArgs e)
    {
        e.Effects = shelf is not null && e.Data.GetDataPresent(DataFormats.FileDrop, autoConvert: false) &&
            (e.AllowedEffects & DragDropEffects.Copy) != 0 ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnFileDrop(object sender, DragEventArgs e)
    {
        OnFileDragOver(sender, e);
        if (e.Effects != DragDropEffects.Copy || shelf is not { } list ||
            e.Data.GetData(DataFormats.FileDrop, autoConvert: false) is not string[] paths)
        {
            e.Effects = DragDropEffects.None;
            return;
        }

        try
        {
            if (list.Add(paths) > 0)
            {
                Update(list);
                return;
            }

            StatusText.Text = "Shelf menerima file yang dapat diakses.";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            StatusText.Text = "File gagal ditambahkan ke Shelf. Coba lagi.";
        }

        e.Effects = DragDropEffects.None;
    }
}
