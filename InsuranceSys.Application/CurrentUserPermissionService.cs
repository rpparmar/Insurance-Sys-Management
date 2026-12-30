using System.Collections.Frozen;
using InsuranceSys.Application.Constants;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Domain.Permissions;

namespace InsuranceSys.Application;

/// <summary>
/// Evaluates the current authenticated caller against Master membership and the employee permission resolver.
/// </summary>
public sealed class CurrentUserPermissionService : ICurrentUserPermissionService
{
    private readonly IAuthenticatedCallerAccessor _callerAccessor;
    private readonly ISubUsersService _subUsersService;
    private readonly IEmployeePermissionResolver _employeePermissionResolver;
    private readonly ITenantConnectionResolver _tenantConnectionResolver;
    private CurrentUserPermissionSnapshot? _snapshot;

    /// <summary>
    /// Creates the current-user decision service.
    /// </summary>
    public CurrentUserPermissionService(
        IAuthenticatedCallerAccessor callerAccessor,
        ISubUsersService subUsersService,
        IEmployeePermissionResolver employeePermissionResolver,
        ITenantConnectionResolver tenantConnectionResolver)
    {
        _callerAccessor = callerAccessor;
        _subUsersService = subUsersService;
        _employeePermissionResolver = employeePermissionResolver;
        _tenantConnectionResolver = tenantConnectionResolver;
    }

    #region Public Methods
    /// <inheritdoc />
    public async Task<CurrentUserPermissionSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var caller = _callerAccessor.GetCaller();
        if (_snapshot != null && _snapshot.Matches(caller))
            return _snapshot;

        _snapshot = await ResolveSnapshotAsync(caller, cancellationToken).ConfigureAwait(false);
        return _snapshot;
    }

    /// <inheritdoc />
    public async Task<PermissionDecision> CheckAsync(
        string permissionCode,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = NormalizeCode(permissionCode);
        if (normalizedCode == null || !PermissionCatalog.Exists(normalizedCode))
        {
            return PermissionDecision.FromOutcome(
                PermissionDecisionOutcome.UnknownPermission,
                permissionCode ?? string.Empty,
                PermissionAuthorizationMessages.UnknownPermission);
        }

        var snapshot = await GetSnapshotAsync(cancellationToken).ConfigureAwait(false);
        return Decide(snapshot, normalizedCode);
    }

    /// <inheritdoc />
    public async Task<PermissionDecision> CheckAllAsync(
        IReadOnlyCollection<string> permissionCodes,
        CancellationToken cancellationToken = default)
    {
        if (permissionCodes == null || permissionCodes.Count == 0)
        {
            return PermissionDecision.FromOutcome(
                PermissionDecisionOutcome.UnknownPermission,
                string.Empty,
                PermissionAuthorizationMessages.UnknownPermission);
        }

        PermissionDecision? firstDenial = null;
        foreach (var permissionCode in permissionCodes)
        {
            var decision = await CheckAsync(permissionCode, cancellationToken).ConfigureAwait(false);
            if (decision.IsAllowed)
                continue;

            firstDenial ??= decision;
            if (decision.Outcome is PermissionDecisionOutcome.Unavailable
                or PermissionDecisionOutcome.Unauthenticated
                or PermissionDecisionOutcome.InvalidIdentity
                or PermissionDecisionOutcome.UnknownPermission)
            {
                return decision;
            }
        }

        return firstDenial ?? PermissionDecision.Allow(string.Join(",", permissionCodes));
    }

    /// <inheritdoc />
    public async Task<PermissionDecision> CheckSelectedOperationAsync(
        PermissionOperationSelection selection,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(selection);

        if (selection.IsCreate == selection.IsEdit)
        {
            return PermissionDecision.FromOutcome(
                PermissionDecisionOutcome.AmbiguousOperation,
                string.Empty,
                PermissionAuthorizationMessages.AmbiguousOperation);
        }

        var permissionCode = selection.IsCreate
            ? selection.CreatePermissionCode
            : selection.EditPermissionCode;
        return await CheckAsync(permissionCode, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, PermissionDecision>> ProjectAsync(
        IReadOnlyCollection<string> permissionCodes,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await GetSnapshotAsync(cancellationToken).ConfigureAwait(false);
        var results = new Dictionary<string, PermissionDecision>(StringComparer.OrdinalIgnoreCase);
        if (permissionCodes == null)
            return results;

        foreach (var permissionCode in permissionCodes)
        {
            var normalizedCode = NormalizeCode(permissionCode);
            if (normalizedCode == null || !PermissionCatalog.Exists(normalizedCode))
            {
                results[permissionCode ?? string.Empty] = PermissionDecision.FromOutcome(
                    PermissionDecisionOutcome.UnknownPermission,
                    permissionCode ?? string.Empty,
                    PermissionAuthorizationMessages.UnknownPermission);
                continue;
            }

            results[normalizedCode] = Decide(snapshot, normalizedCode);
        }

        return results;
    }

    /// <inheritdoc />
    public async Task<bool> HasAnyForPresentationAsync(
        IReadOnlyCollection<string> permissionCodes,
        CancellationToken cancellationToken = default)
    {
        if (permissionCodes == null || permissionCodes.Count == 0)
            return false;

        var projected = await ProjectAsync(permissionCodes, cancellationToken).ConfigureAwait(false);
        return projected.Values.Any(decision => decision.IsAllowed);
    }
    #endregion

    #region Private Helpers
    private async Task<CurrentUserPermissionSnapshot> ResolveSnapshotAsync(
        AuthenticatedCaller caller,
        CancellationToken cancellationToken)
    {
        if (!caller.IsAuthenticated)
            return CreateSnapshot(caller, CurrentUserPermissionStatus.Unauthenticated);

        if (caller.IsAmbiguous
            || caller.UserId is not > 0
            || string.IsNullOrWhiteSpace(caller.RoleName))
        {
            return CreateSnapshot(caller, CurrentUserPermissionStatus.InvalidIdentity);
        }

        if (string.Equals(caller.RoleName, nameof(Roles.SuperAdmin), StringComparison.Ordinal))
        {
            if (caller.AgencyId is > 0)
                return CreateSnapshot(caller, CurrentUserPermissionStatus.InvalidIdentity);

            return CreateSnapshot(caller, CurrentUserPermissionStatus.NoTenantAccess);
        }

        if (caller.AgencyId is not > 0)
            return CreateSnapshot(caller, CurrentUserPermissionStatus.InvalidIdentity);

        try
        {
            var membership = await _subUsersService
                .GetEmployeeMembershipAsync(caller.UserId.Value, caller.AgencyId.Value)
                .ConfigureAwait(false);

            if (membership == null
                || membership.IsDeleted
                || membership.AgencyId != caller.AgencyId
                || !RoleMatchesMaster(caller.RoleName, membership.Role))
            {
                return CreateSnapshot(caller, CurrentUserPermissionStatus.InvalidIdentity);
            }

            var routingIdentity = await _tenantConnectionResolver
                .GetVerifiedTenantRoutingIdentityAsync(caller.AgencyId.Value)
                .ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(routingIdentity))
                return CreateSnapshot(caller, CurrentUserPermissionStatus.Unavailable);

            if (string.Equals(caller.RoleName, nameof(Roles.AgencyAdmin), StringComparison.Ordinal))
            {
                if (!membership.IsActive || membership.IsSubUser)
                    return CreateSnapshot(caller, CurrentUserPermissionStatus.InvalidIdentity);

                return CreateSnapshot(
                    caller,
                    CurrentUserPermissionStatus.AgencyAdmin,
                    PermissionCatalog.AllPermissions
                        .Select(permission => permission.Code)
                        .ToFrozenSet(StringComparer.OrdinalIgnoreCase));
            }

            if (!string.Equals(caller.RoleName, nameof(Roles.Agent), StringComparison.Ordinal)
                || !membership.IsSubUser
                || membership.Role != (int)Roles.Agent)
            {
                return CreateSnapshot(caller, CurrentUserPermissionStatus.InvalidIdentity);
            }

            cancellationToken.ThrowIfCancellationRequested();

            var resolution = await _employeePermissionResolver
                .ResolveAsync(caller.AgencyId.Value, caller.UserId.Value, cancellationToken)
                .ConfigureAwait(false);

            if (!resolution.EmployeeFound || resolution.Permissions == null)
                return CreateSnapshot(caller, CurrentUserPermissionStatus.IneligibleAgent);

            if (resolution.Permissions.ResolutionStatus != EmployeePermissionResolutionStatus.Eligible)
            {
                return CreateSnapshot(
                    caller,
                    CurrentUserPermissionStatus.IneligibleAgent,
                    FrozenSet<string>.Empty);
            }

            return CreateSnapshot(
                caller,
                CurrentUserPermissionStatus.EligibleAgent,
                resolution.Permissions.EffectivePermissions);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return CreateSnapshot(caller, CurrentUserPermissionStatus.Unavailable);
        }
    }

    private static PermissionDecision Decide(CurrentUserPermissionSnapshot snapshot, string permissionCode)
    {
        return snapshot.Status switch
        {
            CurrentUserPermissionStatus.Unauthenticated => PermissionDecision.FromOutcome(
                PermissionDecisionOutcome.Unauthenticated,
                permissionCode,
                PermissionAuthorizationMessages.Unauthenticated),
            CurrentUserPermissionStatus.InvalidIdentity => PermissionDecision.FromOutcome(
                PermissionDecisionOutcome.InvalidIdentity,
                permissionCode,
                PermissionAuthorizationMessages.InvalidIdentity),
            CurrentUserPermissionStatus.Unavailable => PermissionDecision.FromOutcome(
                PermissionDecisionOutcome.Unavailable,
                permissionCode,
                PermissionAuthorizationMessages.Unavailable),
            CurrentUserPermissionStatus.AgencyAdmin or CurrentUserPermissionStatus.EligibleAgent
                when snapshot.EffectivePermissions.Contains(permissionCode)
                => PermissionDecision.Allow(permissionCode),
            _ => PermissionDecision.Deny(permissionCode, PermissionAuthorizationMessages.Forbidden)
        };
    }

    private static CurrentUserPermissionSnapshot CreateSnapshot(
        AuthenticatedCaller caller,
        CurrentUserPermissionStatus status,
        FrozenSet<string>? effectivePermissions = null) => new()
    {
        Status = status,
        IsAuthenticated = caller.IsAuthenticated,
        IsAmbiguous = caller.IsAmbiguous,
        UserId = caller.UserId,
        AgencyId = caller.AgencyId,
        RoleName = caller.RoleName,
        AuthenticationScheme = caller.AuthenticationScheme,
        EffectivePermissions = effectivePermissions ?? FrozenSet<string>.Empty
    };

    private static bool RoleMatchesMaster(string roleName, int masterRole)
    {
        if (string.Equals(roleName, nameof(Roles.AgencyAdmin), StringComparison.Ordinal))
            return masterRole == (int)Roles.AgencyAdmin;

        if (string.Equals(roleName, nameof(Roles.Agent), StringComparison.Ordinal))
            return masterRole == (int)Roles.Agent;

        return false;
    }

    private static string? NormalizeCode(string? permissionCode)
    {
        if (string.IsNullOrWhiteSpace(permissionCode))
            return null;

        return permissionCode.Trim();
    }
    #endregion
}
