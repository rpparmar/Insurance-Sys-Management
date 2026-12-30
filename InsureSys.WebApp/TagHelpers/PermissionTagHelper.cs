using InsuranceSys.Application.Constants;
using InsuranceSys.Application.Interface;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Insurancesys.web.TagHelpers;

/// <summary>
/// Suppresses an annotated element unless the current caller holds the required permission.
/// Absent attributes leave the original markup unchanged.
/// </summary>
[HtmlTargetElement(Attributes = PermissionPresentationConstants.PermissionAttributeName)]
[HtmlTargetElement(Attributes = PermissionPresentationConstants.PermissionAnyAttributeName)]
public sealed class PermissionTagHelper : TagHelper
{
    private readonly ICurrentUserPermissionService _permissionService;

    /// <summary>
    /// Creates the tag helper with the request-scoped current-user decision service.
    /// </summary>
    public PermissionTagHelper(ICurrentUserPermissionService permissionService)
    {
        _permissionService = permissionService;
    }

    /// <inheritdoc />
    public override int Order => PermissionPresentationConstants.TagHelperOrder;

    /// <summary>One catalogue permission required to keep the element.</summary>
    [HtmlAttributeName(PermissionPresentationConstants.PermissionAttributeName)]
    public string? Permission { get; set; }

    /// <summary>Catalogue permissions that keep a presentational group when any one is allowed.</summary>
    [HtmlAttributeName(PermissionPresentationConstants.PermissionAnyAttributeName)]
    public IEnumerable<string>? AnyPermissions { get; set; }

    /// <summary>Current Razor view context. Used only for the request abort token.</summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext? CurrentViewContext { get; set; }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        RemoveControlAttributes(output);

        var hasSingleAttribute = context.AllAttributes.ContainsName(
            PermissionPresentationConstants.PermissionAttributeName);
        var hasAnyAttribute = context.AllAttributes.ContainsName(
            PermissionPresentationConstants.PermissionAnyAttributeName);

        var cancellationToken = CurrentViewContext?.HttpContext.RequestAborted ?? CancellationToken.None;
        var isAllowed = await IsAllowedAsync(
            hasSingleAttribute,
            hasAnyAttribute,
            cancellationToken).ConfigureAwait(false);

        if (!isAllowed)
            output.SuppressOutput();
    }

    private async Task<bool> IsAllowedAsync(
        bool hasSingleAttribute,
        bool hasAnyAttribute,
        CancellationToken cancellationToken)
    {
        if (PermissionTagHelperSpecification.TryGetSingleCode(
            hasSingleAttribute,
            hasAnyAttribute,
            Permission,
            out var permissionCode))
        {
            var decision = await _permissionService
                .CheckAsync(permissionCode, cancellationToken)
                .ConfigureAwait(false);
            return decision.IsAllowed;
        }

        if (PermissionTagHelperSpecification.TryGetAnyCodes(
            hasSingleAttribute,
            hasAnyAttribute,
            AnyPermissions,
            out var permissionCodes))
        {
            return await _permissionService
                .HasAnyForPresentationAsync(permissionCodes, cancellationToken)
                .ConfigureAwait(false);
        }

        return false;
    }

    private static void RemoveControlAttributes(TagHelperOutput output)
    {
        output.Attributes.RemoveAll(PermissionPresentationConstants.PermissionAttributeName);
        output.Attributes.RemoveAll(PermissionPresentationConstants.PermissionAnyAttributeName);
    }
}
