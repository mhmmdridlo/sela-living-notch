using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Sela.App.Features.Shelf;

public partial class ShelfPanel : UserControl
{
    private ShelfList? shelf;
    private IReadOnlyList<string>? displayed;

    public ShelfPanel()
    {
        InitializeComponent();
    }

    internal void Update(ShelfList? list)
    {
        shelf = list;
        if (ReferenceEquals(displayed, list?.Paths) && FileList.ItemsSource is not null)
        {
            return;
        }

        displayed = list?.Paths;
        FileList.ItemsSource = displayed ?? [];
        StatusText.Text = list is null ? "Data Shelf tidak dapat dibuka." : "Seret file dari Explorer ke Shelf.";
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
