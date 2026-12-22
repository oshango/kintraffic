using System.IdentityModel.Tokens.Jwt;
using KinTraffic.Api.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace KinTraffic.Api.Services.Security;

public static class ApiRoles
{
    public const string Administrator = "Administrator";
    public const string Operator = "Operator";
    public const string Supervisor = "Supervisor";
    public const string Technician = "Technician";

    public static IReadOnlyList<string> All { get; } =
    [
        Administrator,
        Operator,
        Supervisor,
        Technician
    ];

    public static bool IsKnown(string? role) =>
        role is not null && All.Contains(role, StringComparer.Ordinal);
}

public static class ApiPermissions
{
    public const string AssetsRead = "assets:read";
    public const string AuditRead = "audit:read";
    public const string BillingRead = "billing:read";
    public const string ContractsRead = "contracts:read";
    public const string FaultsRead = "faults:read";
    public const string InventoryRead = "inventory:read";
    public const string SegmentsRead = "segments:read";
    public const string SegmentsWrite = "segments:write";
    public const string TrafficRead = "traffic:read";
    public const string WorkOrdersRead = "workorders:read";

    public static IReadOnlyList<string> All { get; } =
    [
        AssetsRead,
        AuditRead,
        BillingRead,
        ContractsRead,
        FaultsRead,
        InventoryRead,
        SegmentsRead,
        SegmentsWrite,
        TrafficRead,
        WorkOrdersRead
    ];

    public static bool RoleGrantsPermission(string role, string permission)
    {
        if (!All.Contains(permission, StringComparer.Ordinal))
        {
            return false;
        }

        if (role == ApiRoles.Administrator)
        {
            return true;
        }

        return role switch
        {
            ApiRoles.Supervisor => permission is AssetsRead or FaultsRead or InventoryRead or
                SegmentsRead or TrafficRead or WorkOrdersRead or ContractsRead,
            ApiRoles.Operator or ApiRoles.Technician => permission is AssetsRead or FaultsRead or
                InventoryRead or SegmentsRead or TrafficRead or WorkOrdersRead,
            _ => false
        };
    }
}

public sealed record PermissionRequirement(string Permission) : IAuthorizationRequirement;

public sealed class PermissionAuthorizationHandler(
    UserManager<KinTrafficIdentityAccount> userManager) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var accountId = context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(accountId))
        {
            return;
        }

        var account = await userManager.FindByIdAsync(accountId);
        if (account is null)
        {
            return;
        }

        var roles = await userManager.GetRolesAsync(account);
        if (roles.Any(role => ApiPermissions.RoleGrantsPermission(role, requirement.Permission)))
        {
            context.Succeed(requirement);
        }
    }
}