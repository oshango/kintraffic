using KinTraffic.Api.Persistence;
using KinTraffic.Api.Services.Security;
using KinTraffic.Api.Tests.TestHelpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace KinTraffic.Api.Tests.Integration;

public class IdentityRoleSqlServerMigrationTests
{
    [SqlServerFact]
    public async Task RoleMigrationAndRoleLookup_WorkOnSqlServer()
    {
        var connectionString = Environment.GetEnvironmentVariable("KINTRAFFIC_SQLSERVER_TEST_CONNECTION");
        Assert.False(string.IsNullOrWhiteSpace(connectionString));

        await using var context = new KinTrafficDbContext(
            new DbContextOptionsBuilder<KinTrafficDbContext>()
                .UseSqlServer(connectionString)
                .Options);

        await context.Database.MigrateAsync();
        Assert.Empty(await context.Database.GetPendingMigrationsAsync());

        using var services = AuthenticationTestServices.CreateIdentityServices(context);
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<KinTrafficIdentityAccount>>();
        var roleName = $"Operator-{Guid.NewGuid():N}";
        var userName = $"role-test-{Guid.NewGuid():N}@example.invalid";

        var roleCreated = await roleManager.CreateAsync(new IdentityRole(roleName));
        Assert.True(roleCreated.Succeeded, string.Join(", ", roleCreated.Errors.Select(error => error.Description)));

        var account = new KinTrafficIdentityAccount { UserName = userName, Email = userName };
        var accountCreated = await userManager.CreateAsync(account, "Test-Password-123!-RoleTest");
        Assert.True(accountCreated.Succeeded, string.Join(", ", accountCreated.Errors.Select(error => error.Description)));

        var assigned = await userManager.AddToRoleAsync(account, roleName);
        Assert.True(assigned.Succeeded, string.Join(", ", assigned.Errors.Select(error => error.Description)));

        var storedRoles = await userManager.GetRolesAsync(account);
        Assert.Equal(new[] { roleName }, storedRoles.OrderBy(role => role, StringComparer.Ordinal));

        await userManager.DeleteAsync(account);
        var storedRole = await roleManager.FindByNameAsync(roleName);
        if (storedRole is not null)
        {
            await roleManager.DeleteAsync(storedRole);
        }
    }
}
