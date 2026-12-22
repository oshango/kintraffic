# ADR-005: Server-Side Authorization

- **Status:** Proposed
- **Related issue:** OSH-66
- **Cross-reference:** [ADR-004: First-Party JWT and Refresh Sessions](ADR-004-first-party-jwt-and-refresh-sessions.md)

## Context

OSH-65 authenticates accounts and issues role-free JWT access tokens. OSH-66 must make authenticated users useful only when the server authorizes an explicit resource permission. `UserProfile.Roles` is a business-model `string[]` and is not an Identity role store or authorization source.

## Decision

Use ASP.NET Core Identity roles as the additive role store. Add the standard `AspNetRoles`, `AspNetRoleClaims`, and `AspNetUserRoles` schema through an EF Core migration. Store no role or profile-role data in access tokens.

Authorization must use the validated JWT `sub` claim to load the Identity account and its roles per request. Role claims in the JWT or `UserProfile.Roles` must not grant permissions. Unknown or missing roles grant nothing.

The API defines these permissions:

- `assets:read`
- `audit:read`
- `billing:read`
- `contracts:read`
- `faults:read`
- `inventory:read`
- `segments:read`
- `segments:write`
- `traffic:read`
- `workorders:read`

Every operational controller action is deny-by-default and must have an explicit permission policy or `[AllowAnonymous]`. Login, refresh, logout, and health are anonymous. Anonymous callers receive 401. Authenticated callers without a permission receive 403.

### Role Mapping

| Role | Permissions |
| --- | --- |
| Administrator | All permissions |
| Supervisor | `assets:read`, `contracts:read`, `faults:read`, `inventory:read`, `segments:read`, `traffic:read`, `workorders:read` |
| Operator | `assets:read`, `faults:read`, `inventory:read`, `segments:read`, `traffic:read`, `workorders:read` |
| Technician | `assets:read`, `faults:read`, `inventory:read`, `segments:read`, `traffic:read`, `workorders:read` |

This mapping is Decided (owner-delegated). Approver and date placeholders remain to be completed by the owner.

There is no role hierarchy. `segments:write` is Administrator-only. Billing and audit reads are Administrator-only.

The interim `GET /api/Traffic/signals` and `GET /api/Traffic/signals/{id}` authorization uses `traffic:read`. Most operational routes remain protected by OSH-66 policy while broader route-role policy work remains separate. The Angular application will receive 401 until OSH-67 supplies bearer-token session handling and 403 for authenticated callers without permission.

## Development Provisioning

The guarded Development provisioning command requires `--role` and accepts only `Administrator`, `Operator`, `Supervisor`, or `Technician`. It creates role definitions only when explicitly provisioning an account and does not seed accounts or roles during application startup.

## Consequences

- Access tokens remain role-free.
- Role changes take effect on the next authorization lookup without caching.
- The database role store is the additive source of truth.
- Operational endpoints are fail-closed even if no permission is assigned.
- The migration must be tested against SQL Server; SQLite cannot validate SQL Server role schema.

## Still Open

- Account provisioning, recovery, MFA and administrative role assignment workflows remain outside OSH-66.
- Production role assignments and account-role lifecycle are owner decisions.
- OSH-66 does not protect unrelated future endpoints automatically at compile time; route inventory tests must remain part of the suite.
