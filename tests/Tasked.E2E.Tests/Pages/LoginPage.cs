namespace Tasked.E2E.Tests.Pages;

/// <summary>/login (design.md § 4).</summary>
public sealed class LoginPage(IPage page)
{
    public ILocator Error => page.GetByRole(AriaRole.Alert);

    public Task GotoAsync() => page.GotoAsync("/login");

    public async Task SignInAsync(Account account)
    {
        await page.GetByLabel("Email").FillAsync(account.Email);
        await page.GetByLabel("Password").FillAsync(account.Password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Sign in" }).ClickAsync();
    }

    /// <summary>Signs in and waits for the task list.</summary>
    public async Task<TaskListPage> SignInToTasksAsync(Account account)
    {
        await GotoAsync();
        await SignInAsync(account);
        var tasks = new TaskListPage(page);
        await tasks.WaitForLoadedAsync();
        return tasks;
    }
}
