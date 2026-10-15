using System.Reflection;
using Ecommerce.Api.Controllers;
using Ecommerce.Application.Services;
using Xunit;

namespace Ecommerce.Tests;

public class ArchitectureTests
{
    [Fact]
    public void AuthController_ShouldOnlyDependOnServices_NeverRepositoriesOrDbContext()
    {
        var controllerType = typeof(AuthController);
        var constructors = controllerType.GetConstructors();

        foreach (var ctor in constructors)
        {
            var parameters = ctor.GetParameters();
            foreach (var param in parameters)
            {
                // Must only accept IAuthService or ASP.NET Core framework dependencies
                Assert.True(
                    typeof(IAuthService).IsAssignableFrom(param.ParameterType) ||
                    param.ParameterType.Namespace?.StartsWith("Microsoft") == true,
                    $"Controller constructor must not inject repository or persistence types: {param.ParameterType.FullName}"
                );
            }
        }

        var fields = controllerType.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        foreach (var field in fields)
        {
            Assert.DoesNotContain("Repository", field.FieldType.Name);
            Assert.DoesNotContain("DatabaseContext", field.FieldType.Name);
        }
    }
}
