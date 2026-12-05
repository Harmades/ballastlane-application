using System.Reflection;
using NetArchTest.Rules;

namespace Tasked.Architecture.Tests;

/// <summary>TR-20 to TR-23, TR-27: the Clean Architecture dependency rule.</summary>
public sealed class DependencyRuleTests
{
    private static readonly Assembly Domain = typeof(Domain.AssemblyReference).Assembly;
    private static readonly Assembly Application = typeof(Application.AssemblyReference).Assembly;
    private static readonly Assembly Infrastructure = typeof(Infrastructure.AssemblyReference).Assembly;
    private static readonly Assembly Api = typeof(Program).Assembly;

    [Fact]
    public void TR_20_Domain_depends_on_nothing()
    {
        var result = Types.InAssembly(Domain).ShouldNot()
            .HaveDependencyOnAny("Tasked.Application", "Tasked.Infrastructure", "Tasked.Api", "Npgsql", "Microsoft.AspNetCore", "Microsoft.Extensions")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe(result));
    }

    [Fact]
    public void TR_21_Application_depends_only_on_Domain()
    {
        var result = Types.InAssembly(Application).ShouldNot()
            .HaveDependencyOnAny("Tasked.Infrastructure", "Tasked.Api", "Npgsql", "Microsoft.AspNetCore")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe(result));
    }

    [Fact]
    public void TR_22_Infrastructure_does_not_depend_on_Api()
    {
        var result = Types.InAssembly(Infrastructure).ShouldNot()
            .HaveDependencyOn("Tasked.Api")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe(result));
    }

    [Fact]
    public void TR_22_Only_Infrastructure_uses_Npgsql()
    {
        var result = Types.InAssembly(Api).ShouldNot()
            .HaveDependencyOn("Npgsql")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe(result));
    }

    [Theory]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Dapper")]
    [InlineData("MediatR")]
    [InlineData("Mediator")]
    [InlineData("NHibernate")]
    [InlineData("linq2db")]
    [InlineData("RepoDb")]
    [InlineData("DbUp")]
    [InlineData("FluentMigrator")]
    public void TR_10_TR_12_TR_13_Forbidden_libraries_are_not_referenced(string forbidden)
    {
        var referenced = new[] { Domain, Application, Infrastructure, Api }
            .SelectMany(a => a.GetReferencedAssemblies())
            .Select(a => a.Name ?? string.Empty);

        referenced.ShouldNotContain(name => name.StartsWith(forbidden, StringComparison.OrdinalIgnoreCase));
    }

    private static string Describe(NetArchTest.Rules.TestResult result) =>
        result.FailingTypeNames is null ? string.Empty : string.Join(", ", result.FailingTypeNames);
}
