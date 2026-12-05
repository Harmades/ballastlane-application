namespace Tasked.E2E.Tests.Pages;

/// <summary>/register (design.md § 4).</summary>
public sealed class RegisterPage(IPage page)
{
    public ILocator Email => page.GetByLabel("Email");

    public ILocator Password => page.GetByLabel("Password");

    public Task GotoAsync() => page.GotoAsync("/register");

    public async Task RegisterAsync(Account account)
    {
        await page.GetByLabel("Display name").FillAsync(account.DisplayName);
        await Email.FillAsync(account.Email);
        await Password.FillAsync(account.Password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();
    }
}
