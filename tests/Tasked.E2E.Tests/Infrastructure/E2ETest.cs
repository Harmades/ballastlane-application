using Xunit.Sdk;

namespace Tasked.E2E.Tests.Infrastructure;

/// <summary>
/// Base class for every scenario: a new browser context per test (testing § 2.1), the console guard (§ 2.3), and a
/// trace, screenshot and video kept under <c>TestResults/playwright/</c> only when the test fails.
/// </summary>
[Collection(E2EGroup.Name)]
[Trait("Category", "E2E")]
public abstract class E2ETest(TaskedAppFixture app, BrowserFixture browser) : IAsyncLifetime
{
    private static readonly string ArtifactsRoot = Path.Combine(AppContext.BaseDirectory, "TestResults", "playwright");

    private readonly List<(IBrowserContext Context, string VideoDir)> _contexts = [];

    protected TaskedAppFixture App => app;

    protected ConsoleGuard Guard { get; } = new();

    protected ApiSeeder Api { get; } = new(app.ApiUrl);

    protected IPage Page { get; private set; } = null!;

    /// <summary>Desktop Chromium, 1280×800. <see cref="MobileTests"/> overrides it.</summary>
    protected virtual BrowserNewContextOptions ContextOptions => new() { ViewportSize = new() { Width = 1280, Height = 800 } };

    public virtual async ValueTask InitializeAsync() => Page = await NewPageAsync();

    /// <summary>A page in a new, isolated browser context (E2E-10 opens a second one).</summary>
    protected async Task<IPage> NewPageAsync()
    {
        var videoDir = Path.Combine(ArtifactsRoot, "video-tmp", Guid.NewGuid().ToString("N"));
        var options = ContextOptions;
        options.BaseURL = App.WebUrl.ToString();
        options.IgnoreHTTPSErrors = true; // the API runs on the ASP.NET Core development certificate
        options.RecordVideoDir = videoDir;

        var context = await browser.Browser.NewContextAsync(options);
        context.SetDefaultTimeout(15_000);
        await context.Tracing.StartAsync(new() { Screenshots = true, Snapshots = true, Sources = false });
        _contexts.Add((context, videoDir));

        var page = await context.NewPageAsync();
        Guard.Attach(page);
        return page;
    }

    public async ValueTask DisposeAsync()
    {
        var violations = Guard.Violations;
        var failed = TestContext.Current.TestState?.Result == TestResult.Failed || violations.Count > 0;
        var name = ArtifactName();

        for (var i = 0; i < _contexts.Count; i++)
        {
            var (context, videoDir) = _contexts[i];
            var suffix = _contexts.Count > 1 ? $"-{i + 1}" : string.Empty;
            if (failed)
            {
                Directory.CreateDirectory(ArtifactsRoot);
                foreach (var page in context.Pages)
                {
                    await page.ScreenshotAsync(new() { Path = Path.Combine(ArtifactsRoot, $"{name}{suffix}.png"), FullPage = true });
                }

                await context.Tracing.StopAsync(new() { Path = Path.Combine(ArtifactsRoot, $"{name}{suffix}-trace.zip") });
            }
            else
            {
                await context.Tracing.StopAsync();
            }

            await context.CloseAsync(); // flushes the video
            KeepOrDiscardVideo(videoDir, failed, Path.Combine(ArtifactsRoot, $"{name}{suffix}.webm"));
        }

        Api.Dispose();
        GC.SuppressFinalize(this);

        if (violations.Count > 0)
        {
            throw new XunitException("The browser console was not clean (testing § 2.3):" + Environment.NewLine + string.Join(Environment.NewLine, violations));
        }
    }

    private static void KeepOrDiscardVideo(string videoDir, bool keep, string target)
    {
        if (!Directory.Exists(videoDir))
        {
            return;
        }

        var video = Directory.EnumerateFiles(videoDir, "*.webm").FirstOrDefault();
        if (keep && video is not null)
        {
            File.Move(video, target, overwrite: true);
        }

        Directory.Delete(videoDir, recursive: true);
    }

    private static string ArtifactName()
    {
        var display = TestContext.Current.Test?.TestDisplayName ?? "test";
        var invalid = Path.GetInvalidFileNameChars();
        return new string([.. display.Select(c => invalid.Contains(c) || c == ' ' ? '_' : c)]);
    }
}
