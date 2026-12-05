using static Microsoft.Playwright.Assertions;

namespace Tasked.E2E.Tests.Scenarios;

/// <summary>testing § 2.4: E2E-05 to E2E-11.</summary>
public sealed class TaskCrudTests(TaskedAppFixture app, BrowserFixture browser) : E2ETest(app, browser)
{
    /// <summary>E2E-05: covers AC-12, AC-14.</summary>
    [Fact]
    public async Task E2E_05_the_demo_user_sees_the_seeded_tasks_by_due_date_with_the_overdue_one_highlighted()
    {
        var tasks = await new LoginPage(Page).SignInToTasksAsync(Seed.Demo);

        await Expect(tasks.Items).ToHaveCountAsync(6);
        // Each row's visible text starts with its title.
        var titles = (await tasks.Items.AllInnerTextsAsync()).Select(text => text.Trim().Split('\n')[0].Trim());
        titles.ShouldBe(
        [
            "Renew the office lease",
            "Send meeting notes to the client",
            "Review the Q1 budget draft",
            "Book flights for the conference",
            "Prepare the sprint demo",
            "Plan the team offsite",
        ]);
        await Expect(tasks.Item("Send meeting notes to the client")).ToContainTextAsync("Overdue");
        await Expect(tasks.Item("Renew the office lease")).Not.ToContainTextAsync("Overdue");
    }

    /// <summary>E2E-06: covers AC-10.</summary>
    [Fact]
    public async Task E2E_06_a_new_task_appears_as_not_started()
    {
        var account = await Api.RegisterAsync();
        var tasks = await new LoginPage(Page).SignInToTasksAsync(account);

        var form = await tasks.NewTaskAsync();
        await form.FillAsync(title: "Book a dentist appointment", dueDate: Dates.Today.AddDays(7));
        await form.SubmitAsync();

        await tasks.WaitForLoadedAsync();
        await Expect(tasks.Item("Book a dentist appointment")).ToContainTextAsync("Not started");
    }

    /// <summary>E2E-07: covers AC-11.</summary>
    [Fact]
    public async Task E2E_07_an_empty_title_and_a_past_due_date_show_field_errors_and_create_nothing()
    {
        var account = await Api.RegisterAsync();
        var tasks = await new LoginPage(Page).SignInToTasksAsync(account);

        var form = await tasks.NewTaskAsync();
        await form.FillAsync(dueDate: Dates.Today.AddDays(-1));
        await form.SubmitAsync();

        await Expect(form.Title).ToHaveAccessibleDescriptionAsync("Title is required.");
        await Expect(form.DueDate).ToHaveAccessibleDescriptionAsync("Due date must be today or later.");
        await Expect(form.Title).ToBeFocusedAsync();
        (await Api.ListTasksAsync(account)).ShouldBeEmpty();
    }

    /// <summary>E2E-08: covers AC-13, AC-14.</summary>
    [Fact]
    public async Task E2E_08_status_and_overdue_filters_show_only_matching_tasks()
    {
        var tasks = await new LoginPage(Page).SignInToTasksAsync(Seed.Demo);

        await tasks.FilterByStatusAsync("In progress");
        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("status=inProgress"));
        await Expect(tasks.Items).ToHaveCountAsync(2);
        await Expect(tasks.Item("Send meeting notes to the client")).ToBeVisibleAsync();
        await Expect(tasks.Item("Review the Q1 budget draft")).ToBeVisibleAsync();

        await tasks.ToggleOverdueOnlyAsync();
        await Expect(tasks.Items).ToHaveCountAsync(1);
        await Expect(tasks.Item("Send meeting notes to the client")).ToContainTextAsync("Overdue");

        await tasks.FilterByStatusAsync("Completed");
        await Expect(Page.GetByText("No tasks match these filters")).ToBeVisibleAsync();
    }

    /// <summary>E2E-09: covers AC-15.</summary>
    [Fact]
    public async Task E2E_09_edits_and_completion_persist_after_a_reload()
    {
        var account = await Api.RegisterAsync();
        await Api.CreateTaskAsync(account, "Draft the quarterly report", Dates.Today.AddDays(5));
        var tasks = await new LoginPage(Page).SignInToTasksAsync(account);

        var form = await tasks.EditAsync("Draft the quarterly report");
        await form.FillAsync(title: "Send the quarterly report", status: "Completed");
        await form.SubmitAsync();
        await tasks.WaitForLoadedAsync();

        await Page.ReloadAsync();
        await tasks.WaitForLoadedAsync();
        await Expect(tasks.Items).ToHaveCountAsync(1);
        await Expect(tasks.Item("Send the quarterly report")).ToContainTextAsync("Completed");
    }

    /// <summary>E2E-10: covers AC-16.</summary>
    [Fact]
    public async Task E2E_10_saving_a_task_changed_elsewhere_reports_the_conflict()
    {
        Guard.ExpectHttpError(412);
        var account = await Api.RegisterAsync();
        await Api.CreateTaskAsync(account, "Call the plumber", Dates.Today.AddDays(3));

        var first = await (await new LoginPage(Page).SignInToTasksAsync(account)).EditAsync("Call the plumber");
        await first.WaitForFormAsync();

        var otherPage = await NewPageAsync();
        var second = await (await new LoginPage(otherPage).SignInToTasksAsync(account)).EditAsync("Call the plumber");
        await second.FillAsync(title: "Call the plumber about the leak");
        await second.SubmitAsync();
        await new TaskListPage(otherPage).WaitForLoadedAsync();

        await first.FillAsync(title: "Call the plumber on Monday");
        await first.SubmitAsync();

        await Expect(first.ConflictBanner).ToBeVisibleAsync();
        await Expect(first.Title).ToHaveValueAsync("Call the plumber on Monday"); // the user's input is kept

        await first.ReloadLatestAsync();
        await Expect(first.Title).ToHaveValueAsync("Call the plumber about the leak");
    }

    /// <summary>E2E-11: covers AC-17.</summary>
    [Fact]
    public async Task E2E_11_delete_asks_first_and_cancel_keeps_the_task()
    {
        var account = await Api.RegisterAsync();
        await Api.CreateTaskAsync(account, "Return the library books", Dates.Today.AddDays(2));
        var tasks = await new LoginPage(Page).SignInToTasksAsync(account);

        await tasks.DeleteAsync("Return the library books", confirm: false);
        await Expect(tasks.Item("Return the library books")).ToBeVisibleAsync();

        await tasks.DeleteAsync("Return the library books", confirm: true);
        await Expect(tasks.EmptyState).ToBeVisibleAsync();
        await Expect(Page.GetByText("Task deleted")).ToBeVisibleAsync();
        (await Api.ListTasksAsync(account)).ShouldBeEmpty();
    }
}
