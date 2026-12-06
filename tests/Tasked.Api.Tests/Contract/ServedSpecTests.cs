using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Tasked.Api.Tests.Contract;

[Collection(ApiGroup.Name)]
public sealed class ServedSpecTests(ApiFactory factory)
{
    [Theory]
    [InlineData("/openapi/tasks.yaml", "api/tasks-api.openapi.yaml")]
    [InlineData("/openapi/identity.yaml", "api/identity-api.openapi.yaml")]
    public async Task CT_04_Design_first_files_are_served_byte_for_byte(string url, string spec)
    {
        var client = factory.CreateClient();

        var served = await client.GetByteArrayAsync(new Uri(url, UriKind.Relative), TestContext.Current.CancellationToken);

        served.ShouldBe(await File.ReadAllBytesAsync(RepoPaths.Spec(spec), TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("/scalar")]
    [InlineData("/openapi/tasks.json")]
    [InlineData("/openapi/identity.json")]
    public async Task TR_51_Docs_are_served_anonymously_in_development(string url)
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri(url, UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task TR_51_The_api_root_redirects_to_the_docs()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync(new Uri("/", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location.ShouldBe(new Uri("/scalar", UriKind.Relative));
    }
}
