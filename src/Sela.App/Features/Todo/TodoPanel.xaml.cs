using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Sela.App.Features.Todo;

public partial class TodoPanel : UserControl
{
    private TodoList? tasks;
    private IReadOnlyList<TodoTask>? displayed;

    public TodoPanel()
    {
        InitializeComponent();
    }

    internal void Update(TodoList? list)
    {
        tasks = list;
        if (ReferenceEquals(displayed, list?.Tasks) && TaskList.ItemsSource is not null)
        {
            return;
        }

        var selected = (TaskList.SelectedItem as TodoTask)?.Id;
        displayed = list?.Tasks;
        TaskList.ItemsSource = displayed ?? [];
        TaskList.SelectedItem = displayed?.FirstOrDefault(task => task.Id == selected);
        AddButton.IsEnabled = list is not null;
        StatusText.Text = list is null ? "Data tugas tidak dapat dibuka." :
            displayed?.Count == 0 ? "Belum ada tugas." : "";
        StatusText.Visibility = StatusText.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        SetSelectionControls();
    }

    private void Edit(TodoTask? selected)
    {
        if (tasks is not { } list) return;
        var editor = new TodoEditor(selected, (title, date, time) =>
        {
            if (selected is null) list.Add(title, date, time);
            else list.Edit(selected.Id, title, date, time);
        }) { Owner = Window.GetWindow(this) };
        if (editor.ShowDialog() == true) Update(list);
    }

    private void OnAdd(object sender, RoutedEventArgs e) => Edit(null);
    private void OnEdit(object sender, RoutedEventArgs e)
    {
        if (TaskList.SelectedItem is TodoTask selected) Edit(selected);
    }

    private void OnDelete(object sender, RoutedEventArgs e)
    {
        if (tasks is { } list && TaskList.SelectedItem is TodoTask selected &&
            MessageBox.Show(Window.GetWindow(this), $"Hapus tugas \"{selected.Title}\"?", "Hapus tugas",
                MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
        {
            Apply(() => list.Delete(selected.Id));
        }
    }

    private void OnCompleted(object sender, RoutedEventArgs e)
    {
        if (tasks is { } list && sender is CheckBox { DataContext: TodoTask selected } box)
        {
            Apply(() => list.SetCompleted(selected.Id, box.IsChecked == true));
            box.SetCurrentValue(CheckBox.IsCheckedProperty, list.Tasks.FirstOrDefault(task => task.Id == selected.Id)?.IsCompleted == true);
        }
    }

    private void Apply(Action change)
    {
        try
        {
            change();
            Update(tasks);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            StatusText.Text = "Tugas gagal disimpan. Coba lagi.";
            StatusText.Visibility = Visibility.Visible;
        }
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => SetSelectionControls();
    private void SetSelectionControls() => EditButton.IsEnabled = DeleteButton.IsEnabled = TaskList.SelectedItem is TodoTask;
}
