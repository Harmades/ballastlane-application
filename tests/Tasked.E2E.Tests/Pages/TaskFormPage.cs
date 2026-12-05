namespace Tasked.E2E.Tests.Pages;

/// <summary>/tasks/new and /tasks/:id/edit (design.md § 3 Task form).</summary>
public sealed class TaskFormPage(IPage page)
{
    public ILocator Title => page.GetByLabel("Title");

    public ILocator Description => page.GetByLabel("Description");

    public ILocator Status => page.GetByLabel("Status");

    public ILocator DueDate => page.GetByLabel("Due date");

    public ILocator ConflictBanner => page.GetByRole(AriaRole.Status).Filter(new() { HasText = "This task was changed elsewhere." });

    public ILocator NotFound => page.GetByText("This task doesn't exist or was deleted.");

    public ILocator Heading => page.GetByRole(AriaRole.Heading, new() { NameRegex = new("^(New task|Edit task)$") });

    /// <summary>Waits until the form page has replaced the list (both pages have labelled controls).</summary>
    public async Task WaitForFormAsync()
    {
        await Heading.WaitForAsync();
        await Title.WaitForAsync();
    }

    public async Task FillAsync(string? title = null, DateOnly? dueDate = null, string? status = null)
    {
        await WaitForFormAsync();
        if (title is not null)
        {
            await Title.FillAsync(title);
        }

        if (dueDate is { } due)
        {
            await DueDate.FillAsync(Dates.Iso(due));
        }

        if (status is not null)
        {
            await Status.SelectOptionAsync(new SelectOptionValue { Label = status });
        }
    }

    /// <summary>"Create task" or "Save changes".</summary>
    public Task SubmitAsync() =>
        page.GetByRole(AriaRole.Button, new() { NameRegex = new("^(Create task|Save changes)$") }).ClickAsync();

    public Task ReloadLatestAsync() => page.GetByRole(AriaRole.Button, new() { Name = "Reload" }).ClickAsync();
}
