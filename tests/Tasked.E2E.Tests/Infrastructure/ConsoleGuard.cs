using System.Text.RegularExpressions;

namespace Tasked.E2E.Tests.Infrastructure;

/// <summary>
/// testing § 2.3 (TR-F17): any console error or warning, or uncaught exception, fails the test. The one exception
/// (L-10) is the browser's own network line for a status the test declared with <see cref="ExpectHttpError"/>.
/// </summary>
public sealed partial class ConsoleGuard
{
    private readonly HashSet<int> _expectedStatuses = [];
    private readonly List<string> _violations = [];
    private readonly Lock _gate = new();

    public IReadOnlyList<string> Violations
    {
        get
        {
            lock (_gate)
            {
                return [.. _violations];
            }
        }
    }

    public void ExpectHttpError(int status)
    {
        lock (_gate)
        {
            _expectedStatuses.Add(status);
        }
    }

    public void Attach(IPage page)
    {
        page.Console += (_, message) =>
        {
            if (message.Type is "error" or "warning" && !IsExpectedNetworkLine(message.Text))
            {
                Record($"console.{message.Type}: {message.Text} ({message.Location})");
            }
        };
        page.PageError += (_, error) => Record($"uncaught exception: {error}");
    }

    private bool IsExpectedNetworkLine(string text)
    {
        var match = NetworkLine().Match(text);
        if (!match.Success)
        {
            return false;
        }

        lock (_gate)
        {
            return _expectedStatuses.Contains(int.Parse(match.Groups["status"].Value, System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    private void Record(string violation)
    {
        lock (_gate)
        {
            _violations.Add(violation);
        }
    }

    [GeneratedRegex(@"^Failed to load resource: the server responded with a status of (?<status>\d{3})")]
    private static partial Regex NetworkLine();
}
