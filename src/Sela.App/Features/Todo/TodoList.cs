namespace Sela.App.Features.Todo;

internal sealed class TodoList(TodoStore store)
{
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

    private void Change(Func<TodoTask[], TodoTask[]> change) => Tasks = store.Change(change);
}
