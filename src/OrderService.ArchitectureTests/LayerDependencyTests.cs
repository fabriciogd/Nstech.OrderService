using System.Reflection;
using NetArchTest.Rules;

namespace OrderService.ArchitectureTests;

public class LayerDependencyTests
{
    private const string Domain = "OrderService.Domain";
    private const string Application = "OrderService.Application";
    private const string Infrastructure = "OrderService.Infrastructure";
    private const string Api = "OrderService.Api";

    private const string EntityFrameworkCore = "Microsoft.EntityFrameworkCore";
    private const string AspNetCore = "Microsoft.AspNetCore";

    [Fact]
    public void Domain_References_OnlyBaseClassLibrary()
    {
        var externalReferences = Assembly.Load(Domain)
            .GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => name != "netstandard" && !name.StartsWith("System", StringComparison.Ordinal));

        Assert.Empty(externalReferences);
    }

    [Fact]
    public void Domain_DoesNotDependOn_OuterLayers()
    {
        AssertNoDependency(Domain, Application, Infrastructure, Api);
    }

    [Fact]
    public void Application_DoesNotDependOn_InfrastructureOrApi()
    {
        AssertNoDependency(Application, Infrastructure, Api);
    }

    [Fact]
    public void Application_DoesNotDependOn_PersistenceOrWebFrameworks()
    {
        AssertNoDependency(Application, EntityFrameworkCore, AspNetCore);
    }

    [Fact]
    public void Infrastructure_DoesNotDependOn_Api()
    {
        AssertNoDependency(Infrastructure, Api);
    }

    private static void AssertNoDependency(string layer, params string[] forbidden)
    {
        var result = Types.InAssembly(Assembly.Load(layer))
            .ShouldNot()
            .HaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            $"{layer} depende de camada proibida: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}
