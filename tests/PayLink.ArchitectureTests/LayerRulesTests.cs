using System.Reflection;
using NetArchTest.Rules;
using PayLink.Domain.Common;

namespace PayLink.ArchitectureTests;

public class LayerRulesTests
{
    private static readonly Assembly Domain = typeof(Money).Assembly;
    private static readonly Assembly Application = typeof(PayLink.Application.AssemblyMarker).Assembly;
    private static readonly Assembly Infrastructure = typeof(PayLink.Infrastructure.AssemblyMarker).Assembly;

    [Fact]
    public void Domain_depends_on_no_other_layer_or_framework()
    {
        var result = Types.InAssembly(Domain).ShouldNot()
            .HaveDependencyOnAny("PayLink.Application", "PayLink.Infrastructure", "PayLink.Api",
                                 "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore")
            .GetResult();

        Assert.True(result.IsSuccessful, Failing(result));
    }

    [Fact]
    public void Application_does_not_depend_on_Infrastructure_or_Api()
    {
        var result = Types.InAssembly(Application).ShouldNot()
            .HaveDependencyOnAny("PayLink.Infrastructure", "PayLink.Api")
            .GetResult();

        Assert.True(result.IsSuccessful, Failing(result));
    }

    [Fact]
    public void Infrastructure_does_not_depend_on_Api()
    {
        var result = Types.InAssembly(Infrastructure).ShouldNot()
            .HaveDependencyOn("PayLink.Api")
            .GetResult();

        Assert.True(result.IsSuccessful, Failing(result));
    }

    [Fact]
    public void No_float_or_double_money_properties()
    {
        var words = new[] { "amount", "fee", "total", "balance", "commission" };
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        var offenders = new[] { Domain, Application, Infrastructure }
            .SelectMany(a => a.GetTypes())
            .SelectMany(t => t.GetProperties(all))
            .Where(p => (p.PropertyType == typeof(double) || p.PropertyType == typeof(float))
                        && words.Any(w => p.Name.Contains(w, StringComparison.OrdinalIgnoreCase)))
            .Select(p => $"{p.DeclaringType?.Name}.{p.Name}")
            .ToList();

        Assert.True(offenders.Count == 0, "Money as float/double: " + string.Join(", ", offenders));
    }

    private static string Failing(TestResult r) =>
        "Violations: " + string.Join(", ", r.FailingTypeNames ?? Array.Empty<string>());
}
