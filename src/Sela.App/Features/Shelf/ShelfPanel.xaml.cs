using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Sela.App.Features.Shelf;

public partial class ShelfPanel : UserControl
{
    private ShelfList? shelf;
    private IReadOnlyList<string>? displayed;
    private ShelfFile[] files = [];
    private bool scanning;
    private ShelfFile? dragCandidate;
    private Point dragOrigin;
    private bool draggingOut;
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
        StatusText.Text = list is null ? "Data Shelf tidak dapat dibuka." : "";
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
        DropTarget.Visibility = next.Length == 0 && shelf is not null ? Visibility.Visible : Visibility.Collapsed;
        FileList.Visibility = next.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        if (FileList.ItemsSource is not null && files.SequenceEqual(next))
        {
            return;
        }

        var selected = (FileList.SelectedItem as ShelfFile)?.Path;
        files = next;
        FileList.ItemsSource = files;
        FileList.SelectedItem = files.FirstOrDefault(file => file.Path == selected);
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) =>
        RemoveButton.IsEnabled = shelf is not null && FileList.SelectedItem is ShelfFile;

    private void OnRemove(object sender, RoutedEventArgs e)
    {
        if (shelf is not { } list || FileList.SelectedItem is not ShelfFile file)
        {
            return;
        }

        try
        {
            list.Remove(file.Path);
            Update(list);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            StatusText.Text = "Referensi gagal dihapus. Coba lagi.";
        }
    }

    private void OnDragStart(object sender, MouseButtonEventArgs e)
    {
        var container = e.OriginalSource is DependencyObject visual
            ? ItemsControl.ContainerFromElement(FileList, visual) as ListBoxItem
            : null;
        dragCandidate = container?.Content as ShelfFile;
        dragOrigin = e.GetPosition(FileList);
    }

    private void OnDragEnd(object sender, MouseButtonEventArgs e) => dragCandidate = null;

    private void OnDragMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || dragCandidate is not { } candidate)
        {
            return;
        }

        var offset = e.GetPosition(FileList) - dragOrigin;
        if (Math.Abs(offset.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(offset.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        dragCandidate = null;
        var data = CreateDragData(candidate.Path);
        if (data is null)
        {
            RefreshAvailability();
            return;
        }

        draggingOut = true;
        try
        {
            DragDrop.DoDragDrop(FileList, data, DragDropEffects.Copy);
        }
        finally
        {
            draggingOut = false;
        }
    }

    internal static DataObject? CreateDragData(string path)
    {
        if (!File.Exists(path)) return null;
        var data = new DataObject();
        data.SetData(DataFormats.FileDrop, new[] { path }, autoConvert: false);
        return data;
    }

    private void OnFileDragOver(object sender, DragEventArgs e)
    {
        e.Effects = !draggingOut && shelf is not null && e.Data.GetDataPresent(DataFormats.FileDrop, autoConvert: false) &&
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
