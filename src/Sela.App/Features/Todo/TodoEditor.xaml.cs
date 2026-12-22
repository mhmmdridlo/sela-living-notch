using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Sela.App.Features.Todo;

public partial class TodoEditor : Window
{
    private readonly Action<string, DateOnly?, TimeOnly?> save;

    internal TodoEditor(TodoTask? task, Action<string, DateOnly?, TimeOnly?> save)
    {
        this.save = save;
        InitializeComponent();
        TitleInput.Text = task?.Title ?? "";
        DateInput.Text = task?.Date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";
        TimeInput.Text = task?.Time?.ToString("HH:mm", CultureInfo.InvariantCulture) ?? "";
        Loaded += (_, _) => TitleInput.Focus();
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        DateOnly? date = null;
        if (DateInput.Text.Trim() is { Length: > 0 } text)
        {
            if (!DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            {
                ErrorText.Text = "Tanggal tidak valid.";
                return;
            }

            date = parsed;
        }

        var timeText = TimeInput.Text.Trim();
        TimeOnly? time = null;
        if (timeText.Length > 0)
        {
            if (!TimeOnly.TryParseExact(timeText, ["H:mm", "HH:mm"], CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var parsed))
            {
                ErrorText.Text = "Gunakan jam 24 jam, misalnya 09:30.";
                return;
            }

            time = parsed;
        }

        try
        {
            save(TitleInput.Text, date, time);
            DialogResult = true;
        }
        catch (ArgumentException error)
        {
            ErrorText.Text = error.Message;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            ErrorText.Text = "Tugas gagal disimpan. Coba lagi.";
        }
    }
}
