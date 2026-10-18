using Ecommerce.Api;
using Xunit;
namespace Ecommerce.Tests;
public sealed class ArchitectureBoundaryTests
{
    [Fact]
    public void ApiAssembly_MustNotReferencePersistence()
    {
        var references = typeof(Program).Assembly.GetReferencedAssemblies().Select(x => x.Name).ToList();
        Assert.DoesNotContain("Ecommerce.Persistence", references);
    }
}
