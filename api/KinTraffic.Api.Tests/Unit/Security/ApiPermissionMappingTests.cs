using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using KinTraffic.Api.Persistence;
using KinTraffic.Api.Services.Security;
using KinTraffic.Api.Tests.TestHelpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace KinTraffic.Api.Tests.Unit.Security;

public class ApiPermissionMappingTests
{
    [Fact]
    public void Administrator_ReceivesEveryDefinedPermission()
    {
        Assert.Equal(
            ApiPermissions.All.OrderBy(permission => permission, StringComparer.Ordinal),
            ApiPermissions.All
                .Where(permission => ApiPermissions.RoleGrantsPermission(ApiRoles.Administrator, permission))
                .OrderBy(permission => permission, StringComparer.Ordinal));
    }

    [Fact]
    public void Supervisor_ReceivesOnlySpecifiedReadPermissions()
    {
        Assert.Equal(
            new[]
            {
                ApiPermissions.AssetsRead,
                ApiPermissions.ContractsRead,
                ApiPermissions.FaultsRead,
                ApiPermissions.InventoryRead,
                ApiPermissions.SegmentsRead,
                ApiPermissions.TrafficRead,
                ApiPermissions.WorkOrdersRead
            }.OrderBy(permission => permission, StringComparer.Ordinal),
            GetGrantedPermissions(ApiRoles.Supervisor));
    }

    [Theory]
    [InlineData(ApiRoles.Operator)]
    [InlineData(ApiRoles.Technician)]
    public void OperatorAndTechnician_ReceiveOnlySpecifiedReadPermissions(string role)
    {
        Assert.Equal(
            new[]
            {
                ApiPermissions.AssetsRead,
                ApiPermissions.FaultsRead,
                ApiPermissions.InventoryRead,
                ApiPermissions.SegmentsRead,
                ApiPermissions.TrafficRead,
                ApiPermissions.WorkOrdersRead
            }.OrderBy(permission => permission, StringComparer.Ordinal),
            GetGrantedPermissions(role));
    }

    [Theory]
    [InlineData("Administrator", true)]
    [InlineData("Operator", true)]
    [InlineData("Supervisor", true)]
    [InlineData("Technician", true)]
    [InlineData("administrator", false)]
    [InlineData("Unknown", false)]
    [InlineData(null, false)]
    public void IsKnownRole_AcceptsOnlyCanonicalRoles(string? role, bool expected)
    {
        Assert.Equal(expected, ApiRoles.IsKnown(role));
    }

    [Fact]
    public void UnknownRolesAndPermissions_GrantNothing()
    {
        Assert.False(ApiPermissions.RoleGrantsPermission("Unknown", ApiPermissions.AssetsRead));
        Assert.False(ApiPermissions.RoleGrantsPermission(ApiRoles.Administrator, "unknown:read"));
    }

    [Fact]
    public async Task Handler_IgnoresForgedRoleClaimsAndReadsDatabaseRolesBySub()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        await using var context = database.CreateContext();
        using var services = AuthenticationTestServices.CreateIdentityServices(context);
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<KinTrafficIdentityAccount>>();
        var handler = new PermissionAuthorizationHandler(userManager);

        var account = new KinTrafficIdentityAccount { UserName = "operator@example.invalid", Email = "operator@example.invalid" };
        Assert.True((await userManager.CreateAsync(account, "Test-Password-123!-RoleTest")).Succeeded);

        var forgedPrincipal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(JwtRegisteredClaimNames.Sub, account.Id),
            new Claim("role", ApiRoles.Administrator)
        ], "Bearer"));
        var forgedRequirement = new PermissionRequirement(ApiPermissions.BillingRead);
        var forgedContext = new AuthorizationHandlerContext([forgedRequirement], forgedPrincipal, null);
        await handler.HandleAsync(forgedContext);

        Assert.False(forgedContext.HasSucceeded);

        Assert.True((await roleManager.CreateAsync(new IdentityRole(ApiRoles.Administrator))).Succeeded);
        Assert.True((await userManager.AddToRoleAsync(account, ApiRoles.Administrator)).Succeeded);

        var databasePrincipal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(JwtRegisteredClaimNames.Sub, account.Id)
        ], "Bearer"));
        var databaseRequirement = new PermissionRequirement(ApiPermissions.BillingRead);
        var databaseContext = new AuthorizationHandlerContext([databaseRequirement], databasePrincipal, null);
        await handler.HandleAsync(databaseContext);

        Assert.True(databaseContext.HasSucceeded);
    }

    private static IOrderedEnumerable<string> GetGrantedPermissions(string role) =>
        ApiPermissions.All
            .Where(permission => ApiPermissions.RoleGrantsPermission(role, permission))
            .OrderBy(permission => permission, StringComparer.Ordinal);
}