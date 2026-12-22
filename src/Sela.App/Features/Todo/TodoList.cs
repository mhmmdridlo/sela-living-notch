namespace Sela.App.Features.Todo;

internal sealed class TodoList(TodoStore store)
{
    private readonly Dictionary<Guid, (DateOnly? Date, TimeOnly? Time)> delivered = new();

    internal IReadOnlyList<TodoTask> Tasks { get; private set; } = store.Load();

    internal void Add(string title, DateOnly? date, TimeOnly? time) =>
        Change(tasks => [.. tasks, TodoTask.Create(title, date, time)]);

    internal void Edit(Guid id, string title, DateOnly? date, TimeOnly? time) =>
        Change(tasks => tasks.Select(task => task.Id == id ? task.Edit(title, date, time) : task).ToArray());

    internal void SetCompleted(Guid id, bool complete) =>
        Change(tasks => tasks.Select(task => task.Id == id ? task with { IsCompleted = complete } : task).ToArray());

    internal void Delete(Guid id) => Change(tasks => tasks.Where(task => task.Id != id).ToArray());

    internal TodoTask[] ForView(DateOnly? day) =>
        Tasks.Where(task => day is null || task.Date == day)
            .OrderBy(task => task.Date is null).ThenBy(task => task.Date)
            .ThenBy(task => task.Time is null).ThenBy(task => task.Time).ToArray();

    internal TodoTask[] TakeDue(DateTime localNow)
    {
        var due = Tasks.Where(task => !task.IsCompleted && task.Date is { } date && task.Time is { } time &&
                date.ToDateTime(time) <= localNow && delivered.GetValueOrDefault(task.Id) != (task.Date, task.Time))
            .OrderBy(task => task.Date).ThenBy(task => task.Time).ToArray();
        foreach (var task in due)
        {
            delivered[task.Id] = (task.Date, task.Time);
        }

        return due;
    }

    private void Change(Func<TodoTask[], TodoTask[]> change)
    {
        Tasks = store.Change(change);
        var scheduled = Tasks.ToDictionary(task => task.Id, task => (task.Date, task.Time));
        foreach (var id in delivered.Keys.ToArray())
        {
            if (!scheduled.TryGetValue(id, out var timing) || delivered[id] != timing)
            {
                delivered.Remove(id);
            }
        }
    }
}
