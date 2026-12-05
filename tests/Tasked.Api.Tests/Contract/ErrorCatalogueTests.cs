using System.Text.RegularExpressions;
using Microsoft.OpenApi;
using Tasked.Domain.Common;

namespace Tasked.Api.Tests.Contract;

public sealed partial class ErrorCatalogueTests
{
    [Fact]
    public async Task CT_05_Catalogue_OpenApi_enums_and_ErrorCodes_agree()
    {
        var catalogue = await CatalogueAsync();
        var openApi = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var document in await ContractDocuments.GetAsync())
        {
            var schema = document.Components!.Schemas!["ErrorCode"];
            openApi.UnionWith(schema.Enum!.Select(v => v!.GetValue<string>()));
        }

        var constants = typeof(ErrorCodes).GetFields()
            .Where(f => f.IsLiteral)
            .Select(f => (string)f.GetRawConstantValue()!)
            .ToHashSet(StringComparer.Ordinal);

        openApi.ShouldBe(catalogue, ignoreOrder: true);
        constants.ShouldBe(catalogue, ignoreOrder: true);
    }

    private static async Task<SortedSet<string>> CatalogueAsync()
    {
        var text = await File.ReadAllTextAsync(RepoPaths.Spec("business-rules.md"), TestContext.Current.CancellationToken);
        var section = text[text.IndexOf("## Error code catalogue", StringComparison.Ordinal)..];
        return new SortedSet<string>(CodeRow().Matches(section).Select(m => m.Groups[1].Value), StringComparer.Ordinal);
    }

    [GeneratedRegex(@"^\| `([A-Za-z]+)` \| \d{3} \|", RegexOptions.Multiline)]
    private static partial Regex CodeRow();
}
