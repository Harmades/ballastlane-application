using Microsoft.OpenApi;

namespace Tasked.Api.Tests.Contract;

/// <summary>CT-01: the documents generated from code match the design-first YAML.</summary>
[Collection(ApiGroup.Name)]
public sealed class DocumentDriftTests(ApiFactory factory)
{
    [Theory]
    [InlineData("tasks", "api/tasks-api.openapi.yaml")]
    [InlineData("identity", "api/identity-api.openapi.yaml")]
    public async Task CT_01_Generated_document_matches_the_contract(string name, string spec)
    {
        var client = factory.CreateClient();
        var json = await client.GetStringAsync(new Uri($"/openapi/{name}.json", UriKind.Relative), TestContext.Current.CancellationToken);
        var dump = Path.Combine(RepoPaths.Root, "TestResults", $"openapi-{name}.generated.json");
        Directory.CreateDirectory(Path.GetDirectoryName(dump)!);
        await File.WriteAllTextAsync(dump, json, TestContext.Current.CancellationToken); // for diagnosing a drift
        await using var generatedStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json));
        var generated = await ContractDocuments.LoadAsync(generatedStream, "json");
        await using var specStream = File.OpenRead(RepoPaths.Spec(spec));
        var contract = await ContractDocuments.LoadAsync(specStream, "yaml");

        var expected = OpenApiNormalizer.Normalize(contract);
        var actual = OpenApiNormalizer.Normalize(generated);

        var missing = expected.Except(actual).Select(l => $"  missing in code:     {l}");
        var extra = actual.Except(expected).Select(l => $"  not in the contract: {l}");
        var diff = missing.Concat(extra).ToArray();
        diff.ShouldBeEmpty($"{name} drifted from {spec}:{Environment.NewLine}{string.Join(Environment.NewLine, diff)}");
    }
}
