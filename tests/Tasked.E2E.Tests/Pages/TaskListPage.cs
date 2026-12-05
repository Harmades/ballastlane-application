namespace Tasked.E2E.Tests.Pages;

/// <summary>/tasks. Works on both layouts: rows from 768 px, cards with a ⋯ menu below (design.md § 3).</summary>
public sealed class TaskListPage(IPage page)
{
    public ILocator Heading => page.GetByRole(AriaRole.Heading, new() { Name = "My tasks" });

    /// <summary>The visible list; the other layout's list is display:none and so not in the accessibility tree.</summary>
    public ILocator List => page.GetByRole(AriaRole.List, new() { Name = "Tasks", Exact = true });

    public ILocator Items => List.GetByRole(AriaRole.Listitem);

    public ILocator EmptyState => page.GetByText("No tasks yet");

    public Task GotoAsync(string query = "") => page.GotoAsync("/tasks" + query);

    public async Task WaitForLoadedAsync()
    {
        await page.WaitForURLAsync("**/tasks**");
        await Heading.WaitForAsync();
        await page.GetByRole(AriaRole.List, new() { Name = "Loading tasks" }).WaitForAsync(new() { State = WaitForSelectorState.Detached });
    }

    public ILocator Item(string title) => Items.Filter(new() { HasText = title });

    public async Task<TaskFormPage> NewTaskAsync()
    {
        await page.GetByRole(AriaRole.Link, new() { Name = "New task" }).First.ClickAsync();
        return new TaskFormPage(page);
    }

    public async Task<TaskFormPage> EditAsync(string title)
    {
        if (IsMobile())
        {
            await OpenActionsAsync(title);
            await page.GetByRole(AriaRole.Menuitem, new() { Name = "Edit" }).ClickAsync();
        }
        else
        {
            await page.GetByRole(AriaRole.Link, new() { Name = $"Edit {title}" }).ClickAsync();
        }

        return new TaskFormPage(page);
    }

    public Task ToggleCompleteAsync(string title) =>
        Item(title).GetByRole(AriaRole.Button, new() { NameRegex = new("^Mark as ") }).ClickAsync();

    /// <summary>Opens the delete confirmation and answers it.</summary>
    public async Task DeleteAsync(string title, bool confirm)
    {
        if (IsMobile())
        {
            await OpenActionsAsync(title);
            await page.GetByRole(AriaRole.Menuitem, new() { Name = "Delete" }).ClickAsync();
        }
        else
        {
            await page.GetByRole(AriaRole.Button, new() { Name = $"Delete {title}" }).ClickAsync();
        }

        var dialog = page.GetByRole(AriaRole.Alertdialog, new() { Name = "Delete task?" });
        await dialog.GetByRole(AriaRole.Button, new() { Name = confirm ? "Delete" : "Cancel" }).ClickAsync();
        await dialog.WaitForAsync(new() { State = WaitForSelectorState.Detached });
    }

    public async Task FilterByStatusAsync(string label)
    {
        if (IsMobile())
        {
            await page.GetByRole(AriaRole.Combobox, new() { Name = "Status" }).SelectOptionAsync(new SelectOptionValue { Label = label });
        }
        else
        {
            await page.GetByRole(AriaRole.Radiogroup, new() { Name = "Status" }).GetByRole(AriaRole.Radio, new() { Name = label }).ClickAsync();
        }
    }

    public Task ToggleOverdueOnlyAsync() => page.GetByRole(AriaRole.Switch, new() { Name = "Overdue only" }).ClickAsync();

    private Task OpenActionsAsync(string title) =>
        page.GetByRole(AriaRole.Button, new() { Name = $"Actions for {title}" }).ClickAsync();

    private bool IsMobile() => (page.ViewportSize?.Width ?? 1280) < 768;
}
