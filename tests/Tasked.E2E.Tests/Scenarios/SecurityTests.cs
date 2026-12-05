using static Microsoft.Playwright.Assertions;

namespace Tasked.E2E.Tests.Scenarios;

/// <summary>testing § 2.4: E2E-12.</summary>
public sealed class SecurityTests(TaskedAppFixture app, BrowserFixture browser) : E2ETest(app, browser)
{
    /// <summary>E2E-12: covers AC-18.</summary>
    [Fact]
    public async Task E2E_12_another_users_task_url_shows_not_found()
    {
        Guard.ExpectHttpError(404);
        var demoTask = (await Api.ListTasksAsync(Seed.Demo))[0];
        await new LoginPage(Page).SignInToTasksAsync(Seed.Alex);

        await Page.GotoAsync($"/tasks/{demoTask.Id}/edit");

        await Expect(new TaskFormPage(Page).NotFound).ToBeVisibleAsync();
        await Expect(Page).ToHaveTitleAsync("Not found · Tasked");
        await Expect(Page.GetByText(demoTask.Title)).ToHaveCountAsync(0);
    }
}
