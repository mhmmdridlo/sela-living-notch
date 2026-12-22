namespace Sela.App.Features.Todo;

internal sealed record TodoTask(Guid Id, string Title, bool IsCompleted, DateOnly? Date, TimeOnly? Time, bool ReminderClaimed = false)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public string ScheduleLabel => (Date, Time) switch
    {
        ({ } date, { } time) => $"{date:dd MMM} {time:HH:mm}",
        ({ } date, null) => $"{date:dd MMM}",
        _ => ""
    };

    internal static TodoTask Create(string title, DateOnly? date, TimeOnly? time) =>
        new(Guid.NewGuid(), ValidateTitle(title), false, date, ValidateTime(date, time));

    internal TodoTask Edit(string title, DateOnly? date, TimeOnly? time) =>
        this with
        {
            Title = ValidateTitle(title),
            Date = date,
            Time = ValidateTime(date, time),
            ReminderClaimed = ReminderClaimed && Date == date && Time == time
        };

    private static string ValidateTitle(string title)
    {
        var trimmed = title.Trim();
        if (trimmed.Length is < 1 or > 160)
        {
            throw new ArgumentException("Judul tugas harus berisi 1 sampai 160 karakter.");
        }

        return trimmed;
    }

    private static TimeOnly? ValidateTime(DateOnly? date, TimeOnly? time) =>
        date is null && time is not null
            ? throw new ArgumentException("Pilih tanggal untuk tugas yang memiliki jam.")
            : time;
}
