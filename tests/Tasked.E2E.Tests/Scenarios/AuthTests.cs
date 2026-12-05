using static Microsoft.Playwright.Assertions;

namespace Tasked.E2E.Tests.Scenarios;

/// <summary>testing § 2.4: E2E-01 to E2E-04 and E2E-13.</summary>
public sealed class AuthTests(TaskedAppFixture app, BrowserFixture browser) : E2ETest(app, browser)
{
    /// <summary>E2E-01: covers AC-01, AC-04.</summary>
    [Fact]
    public async Task E2E_01_register_then_sign_in_lands_on_an_empty_task_list()
    {
        var account = ApiSeeder.NewAccount();
        var register = new RegisterPage(Page);
        await register.GotoAsync();
        await register.RegisterAsync(account);

        var tasks = new TaskListPage(Page);
        await tasks.WaitForLoadedAsync();
        await Expect(tasks.EmptyState).ToBeVisibleAsync();

        await Page.GetByRole(AriaRole.Button, new() { NameRegex = new("^Account menu") }).ClickAsync();
        await Page.GetByRole(AriaRole.Menuitem, new() { Name = "Sign out" }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/login$"));

        await new LoginPage(Page).SignInToTasksAsync(account);
        await Expect(tasks.EmptyState).ToBeVisibleAsync();
    }

    /// <summary>E2E-02: covers AC-02, AC-03.</summary>
    [Fact]
    public async Task E2E_02_a_weak_password_names_the_rule_and_a_taken_email_says_it_is_already_registered()
    {
        Guard.ExpectHttpError(409);
        var register = new RegisterPage(Page);
        await register.GotoAsync();

        await register.RegisterAsync(Seed.Demo with { Email = "DEMO@tasked.local", Password = "onlyletters" });
        await Expect(register.Password).ToHaveAccessibleDescriptionAsync("Password must contain at least one digit.");

        await register.RegisterAsync(Seed.Demo with { Email = "DEMO@tasked.local", Password = "Another-pass-1" });

        await Expect(register.Email).ToHaveAccessibleDescriptionAsync("This email is already registered");
        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/register$"));
    }

    /// <summary>E2E-03: covers AC-05.</summary>
    [Fact]
    public async Task E2E_03_a_wrong_password_shows_the_generic_error_and_stays_on_login()
    {
        Guard.ExpectHttpError(400);
        var login = new LoginPage(Page);
        await login.GotoAsync();

        await login.SignInAsync(Seed.Demo with { Password = "Wrong-pass-1" });

        await Expect(login.Error).ToHaveTextAsync("Invalid email or password");
        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/login$"));
    }

    /// <summary>E2E-04: covers AC-06.</summary>
    [Fact]
    public async Task E2E_04_the_task_list_redirects_guests_to_sign_in()
    {
        await new TaskListPage(Page).GotoAsync();

        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex(@"/login\?returnUrl=%2Ftasks$"));
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Sign in" })).ToBeVisibleAsync();
    }

    /// <summary>E2E-13: covers AC-07.</summary>
    [Fact]
    public async Task E2E_13_an_expired_session_sends_the_user_back_to_sign_in()
    {
        Guard.ExpectHttpError(401);
        var account = await Api.RegisterAsync();
        await new LoginPage(Page).SignInToTasksAsync(account);

        // The API stops accepting the token: same claims and expiry, broken signature.
        await Page.EvaluateAsync(
            "() => { const t = sessionStorage.getItem('tasked.token'); sessionStorage.setItem('tasked.token', t.slice(0, t.lastIndexOf('.') + 1) + 'invalid-signature'); }");
        await Page.ReloadAsync();

        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/login"));
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Sign in" })).ToBeVisibleAsync();
        (await Page.EvaluateAsync<string?>("() => sessionStorage.getItem('tasked.token')")).ShouldBeNull();
    }
}
