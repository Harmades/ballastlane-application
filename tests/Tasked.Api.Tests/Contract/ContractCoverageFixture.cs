using Tasked.Api.Tests.Contract;

[assembly: AssemblyFixture(typeof(ContractCoverageFixture))]

namespace Tasked.Api.Tests.Contract;

/// <summary>
/// CT-03: after every test in the assembly has run, every declared (operation, status) pair — except
/// <c>default</c> and 5xx — must have been exercised at least once. A gap fails the test run.
/// </summary>
public sealed class ContractCoverageFixture : IAsyncDisposable
{
    public async ValueTask DisposeAsync()
    {
        // Only enforce when the full suite ran (a filtered run exercises a subset on purpose).
        if (Environment.GetEnvironmentVariable("TASKED_SKIP_CONTRACT_COVERAGE") == "1" || ContractClient.Exercised.IsEmpty)
        {
            return;
        }

        var declared = await ContractDocuments.DeclaredResponsesAsync();
        var missing = declared.Where(d => !ContractClient.Exercised.ContainsKey(d)).ToArray();
        var report = $"Contract coverage: {declared.Count - missing.Length}/{declared.Count} responses exercised"
            + string.Concat(missing.Select(m => $"{Environment.NewLine}  MISSING  {m}"));
        var output = Path.Combine(Infrastructure.RepoPaths.Root, "TestResults", "contract-coverage.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        await File.WriteAllTextAsync(output, report);

        if (missing.Length > 0)
        {
            throw new InvalidOperationException(report);
        }
    }
}
