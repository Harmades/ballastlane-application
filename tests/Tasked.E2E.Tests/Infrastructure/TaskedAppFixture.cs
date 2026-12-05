using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;

namespace Tasked.E2E.Tests.Infrastructure;

/// <summary>
/// testing § 2.1: one real AppHost per test run (PostgreSQL container, API, Angular), started by
/// Aspire.Hosting.Testing. URLs come from Aspire, never hard-coded.
/// </summary>
public sealed class TaskedAppFixture : IAsyncLifetime
{
    private static readonly TimeSpan StartupTimeout = TimeSpan.FromMinutes(6);

    private DistributedApplication? _app;

    public Uri WebUrl { get; private set; } = null!;

    public Uri ApiUrl { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        using var timeout = new CancellationTokenSource(StartupTimeout);
        var cancellationToken = timeout.Token;

        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.Tasked_AppHost>(cancellationToken);

        // A fresh database every run: the developer's data volume is never touched, and the seed (TR-83) is predictable.
        foreach (var container in builder.Resources.OfType<ContainerResource>())
        {
            foreach (var mount in container.Annotations.OfType<ContainerMountAnnotation>().ToList())
            {
                container.Annotations.Remove(mount);
            }
        }

        _app = await builder.BuildAsync(cancellationToken);
        await _app.StartAsync(cancellationToken);
        await _app.ResourceNotifications.WaitForResourceHealthyAsync("api", cancellationToken);
        await _app.ResourceNotifications.WaitForResourceAsync("web", KnownResourceStates.Running, cancellationToken);

        ApiUrl = _app.GetEndpoint("api", "https");
        WebUrl = _app.GetEndpoint("web", "http");
        await WaitForWebAsync(cancellationToken);
    }

    /// <summary>`ng serve` reports Running before its first compile finishes, so wait for the page and its config.</summary>
    private async Task WaitForWebAsync(CancellationToken cancellationToken)
    {
        using var http = new HttpClient { BaseAddress = WebUrl, Timeout = TimeSpan.FromSeconds(10) };
        while (true)
        {
            try
            {
                using var page = await http.GetAsync(new Uri("/", UriKind.Relative), cancellationToken);
                using var config = await http.GetAsync(new Uri("/config.json", UriKind.Relative), cancellationToken);
                if (page.IsSuccessStatusCode && config.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
                // not listening yet
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // a slow first compile
            }

            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }
}
