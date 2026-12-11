using System.Reflection;
using NetArchTest.Rules;

namespace OrderService.ArchitectureTests.Layers;

public class LayerDependencyTests
{
    private const string Domain = "OrderService.Domain";
    private const string Application = "OrderService.Application";
    private const string Infrastructure = "OrderService.Infrastructure";
    private const string Postgres = "OrderService.Infrastructure.Data.Postgres";
    private const string Queries = "OrderService.Infrastructure.Data.Queries";
    private const string Security = "OrderService.Infrastructure.Security";
    private const string Caching = "OrderService.Infrastructure.Caching";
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

    [Theory]
    [InlineData(Postgres)]
    [InlineData(Queries)]
    [InlineData(Security)]
    [InlineData(Caching)]
    public void Infrastructure_DoesNotDependOn_Api(string project)
    {
        AssertNoDependency(project, Api);
    }

    [Fact]
    public void Postgres_DoesNotDependOn_OtherInfrastructure()
    {
        AssertNoDependency(Postgres, Queries, Security, Caching);
    }

    [Fact]
    public void Security_DoesNotDependOn_Data()
    {
        AssertNoDependency(Security, Postgres, Queries, EntityFrameworkCore);
    }

    [Fact]
    public void Caching_DoesNotDependOn_Data()
    {
        AssertNoDependency(Caching, Postgres, Queries, Security, EntityFrameworkCore);
    }

    [Fact]
    public void Application_DoesNotDependOn_CachingLibraries()
    {
        AssertNoDependency(Application, "Microsoft.Extensions.Caching", "StackExchange.Redis");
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
