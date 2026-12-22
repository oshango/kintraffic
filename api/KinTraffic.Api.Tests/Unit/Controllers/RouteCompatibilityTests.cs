using System.Reflection;
using KinTraffic.Api.Controllers;
using KinTraffic.Api.Services.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Xunit;

namespace KinTraffic.Api.Tests.Unit.Controllers;

public class RouteCompatibilityTests
{
    [Theory]
    [InlineData(typeof(AssetController), "api/[controller]", "api/assets")]
    [InlineData(typeof(FaultController), "api/[controller]", "api/faults")]
    public void Controller_ExposesLegacyAndPluralRoutes(Type controllerType, params string[] expectedRoutes)
    {
        var routeTemplates = controllerType.GetCustomAttributes(typeof(RouteAttribute), inherit: false)
            .Cast<RouteAttribute>()
            .Select(route => route.Template);

        foreach (var expectedRoute in expectedRoutes)
        {
            Assert.Contains(expectedRoute, routeTemplates);
        }
    }

    [Fact]
    public void EveryControllerAction_IsExplicitlyAnonymousOrPermissionProtected()
    {
        var controllerTypes = typeof(AuthController).Assembly.GetTypes()
            .Where(type => typeof(ControllerBase).IsAssignableFrom(type) && !type.IsAbstract)
            .ToArray();

        foreach (var controllerType in controllerTypes)
        {
            foreach (var method in controllerType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                         .Where(method => method.GetCustomAttributes<HttpMethodAttribute>().Any()))
            {
                var allowAnonymous = method.GetCustomAttributes<AllowAnonymousAttribute>().Any()
                    || method.DeclaringType?.GetCustomAttributes<AllowAnonymousAttribute>().Any() == true;
                var authorize = method.GetCustomAttributes<AuthorizeAttribute>().SingleOrDefault();

                if (allowAnonymous)
                {
                    var isAuthAnonymous = controllerType == typeof(AuthController)
                        && method.Name is nameof(AuthController.Login) or nameof(AuthController.Refresh) or nameof(AuthController.Logout);
                    var isHealthAnonymous = controllerType == typeof(HealthController)
                        && method.Name == nameof(HealthController.Get);
                    Assert.True(isAuthAnonymous || isHealthAnonymous,
                        $"Unexpected anonymous action: {controllerType.Name}.{method.Name}");
                    continue;
                }

                Assert.NotNull(authorize);
                Assert.False(string.IsNullOrWhiteSpace(authorize!.Policy));
                Assert.Contains(authorize.Policy, ApiPermissions.All);
            }
        }
    }
}
