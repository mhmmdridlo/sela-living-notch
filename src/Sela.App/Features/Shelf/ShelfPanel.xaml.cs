using System.Windows;
using System.Windows.Controls;

namespace Sela.App.Features.Shelf;

public partial class ShelfPanel : UserControl
{
    private readonly ShelfList shelf = new();

    public ShelfPanel()
    {
        InitializeComponent();
    }

    private void OnFileDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop, autoConvert: false) &&
            (e.AllowedEffects & DragDropEffects.Copy) != 0 ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnFileDrop(object sender, DragEventArgs e)
    {
        OnFileDragOver(sender, e);
        if (e.Effects != DragDropEffects.Copy || e.Data.GetData(DataFormats.FileDrop, autoConvert: false) is not string[] paths)
        {
            e.Effects = DragDropEffects.None;
            return;
        }

        var files = ShelfList.AcceptFiles(paths);
        if (files.Length == 0)
        {
            StatusText.Text = "Shelf menerima file yang dapat diakses.";
            e.Effects = DragDropEffects.None;
            return;
        }

        shelf.Add(files);
        FileList.ItemsSource = shelf.Paths;
        StatusText.Text = "Seret file dari Explorer ke Shelf.";
    }
}
