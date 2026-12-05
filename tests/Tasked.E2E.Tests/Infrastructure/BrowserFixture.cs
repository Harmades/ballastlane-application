namespace Tasked.E2E.Tests.Infrastructure;

/// <summary>testing § 2.1: one Chromium per run; each test gets new contexts (see <see cref="E2ETest"/>).</summary>
public sealed class BrowserFixture : IAsyncLifetime
{
    private IPlaywright? _playwright;

    public IBrowser Browser { get; private set; } = null!;

    public IBrowserType Chromium => _playwright!.Chromium;

    public async ValueTask InitializeAsync()
    {
        _playwright = await Playwright.CreateAsync();
        Browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
    }

    public async ValueTask DisposeAsync()
    {
        if (Browser is not null)
        {
            await Browser.DisposeAsync();
        }

        _playwright?.Dispose();
    }
}

[CollectionDefinition(Name)]
public sealed class E2EGroup : ICollectionFixture<TaskedAppFixture>, ICollectionFixture<BrowserFixture>
{
    public const string Name = "E2E";
}
