using static Microsoft.Playwright.Assertions;

namespace Tasked.E2E.Tests.Scenarios;

/// <summary>testing § 2.4: E2E-14, on the mobile profile (360×740, touch).</summary>
public sealed class MobileTests(TaskedAppFixture app, BrowserFixture browser) : E2ETest(app, browser)
{
    protected override BrowserNewContextOptions ContextOptions => new()
    {
        ViewportSize = new() { Width = 360, Height = 740 },
        IsMobile = true,
        HasTouch = true,
    };

    /// <summary>E2E-14: covers AC-19.</summary>
    [Fact]
    public async Task E2E_14_the_main_path_works_at_360px_without_horizontal_scrolling()
    {
        var account = await Api.RegisterAsync();
        var login = new LoginPage(Page);
        await login.GotoAsync();
        await AssertNoHorizontalScrollAsync();

        var tasks = await login.SignInToTasksAsync(account);
        var form = await tasks.NewTaskAsync();
        await form.FillAsync(title: "Water the plants", dueDate: Dates.Today.AddDays(1));
        await AssertNoHorizontalScrollAsync();
        await form.SubmitAsync();

        await tasks.WaitForLoadedAsync();
        await Expect(tasks.Item("Water the plants")).ToContainTextAsync("Tomorrow");
        await AssertNoHorizontalScrollAsync();

        await tasks.ToggleCompleteAsync("Water the plants");
        await Expect(tasks.Item("Water the plants")).ToContainTextAsync("Completed");

        await tasks.DeleteAsync("Water the plants", confirm: true);
        await Expect(tasks.EmptyState).ToBeVisibleAsync();
        await AssertNoHorizontalScrollAsync();
    }

    private async Task AssertNoHorizontalScrollAsync()
    {
        var overflow = await Page.EvaluateAsync<int>("() => document.documentElement.scrollWidth - document.documentElement.clientWidth");
        overflow.ShouldBeLessThanOrEqualTo(0);
    }
}
