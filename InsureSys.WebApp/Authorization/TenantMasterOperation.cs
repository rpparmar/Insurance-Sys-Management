using System.Globalization;
using InsuranceSys.Application.Constants;
using InsuranceSys.Application.DTO;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Primitives;

namespace Insurancesys.web.Authorization;

/// <summary>Validates operation identifiers and applies the current-user permission decision.</summary>
internal static class TenantMasterOperation
{
    public static int? ReadFormRouteId(HttpRequest request, string idField)
    {
        if (request.Query.ContainsKey("id") || request.Query.ContainsKey(idField))
            return null;

        if (!request.RouteValues.TryGetValue("id", out var routeId))
            return 0;

        return ParseId(Convert.ToString(routeId, CultureInfo.InvariantCulture), allowZero: false);
    }

    public static int? ReadSaveId(HttpRequest request, ModelStateDictionary modelState, string idField, int boundId, bool postedEditMode)
    {
        if (!request.HasFormContentType || request.RouteValues.ContainsKey("id")
            || request.Query.ContainsKey("id") || request.Query.ContainsKey(idField)
            || request.Query.ContainsKey("IsEditMode") || request.Form.ContainsKey("id")
            || !modelState.TryGetValue(idField, out var idEntry) || idEntry.Errors.Count != 0
            || !modelState.TryGetValue("IsEditMode", out var modeEntry) || modeEntry.Errors.Count != 0)
            return null;

        var id = ParseId(request.Form[idField]);
        var mode = request.Form["IsEditMode"];
        return id.HasValue && id.Value == boundId
            && mode.Count == 1 && bool.TryParse(mode[0], out var isEdit)
            && isEdit == postedEditMode && isEdit == (id.Value > 0)
                ? id
                : null;
    }

    public static bool IsValidDeleteId(HttpRequest request, int boundId)
    {
        var queryId = request.Query["id"];
        var formId = request.HasFormContentType ? request.Form["id"] : StringValues.Empty;
        var hasRouteId = request.RouteValues.TryGetValue("id", out var routeId);
        var providedValues = queryId.Count + formId.Count + (hasRouteId ? 1 : 0);
        if (boundId <= 0 || providedValues != 1)
            return false;

        var id = hasRouteId
            ? ParseId(Convert.ToString(routeId, CultureInfo.InvariantCulture), allowZero: false)
            : ParseId(queryId.Count == 1 ? queryId : formId);
        return id == boundId;
    }

    public static int? ReadRemoteId(HttpRequest request, string field)
    {
        if (request.RouteValues.ContainsKey("id") || request.Query.ContainsKey("id")
            || (request.HasFormContentType && request.Form.ContainsKey("id")))
            return null;

        var query = request.Query[field];
        var form = request.HasFormContentType ? request.Form[field] : StringValues.Empty;
        if (query.Count > 0 && form.Count > 0)
            return null;

        return ParseId(query.Count > 0 ? query : form);
    }

    public static async Task<IActionResult?> AuthorizeAsync(
        Controller controller, PermissionOperationAuthorizer authorizer, int? id, string create, string edit)
    {
        var context = controller.HttpContext;
        var decision = await authorizer.AuthorizeSelectedOperationAsync(new()
        {
            IsCreate = id == 0,
            IsEdit = id > 0,
            CreatePermissionCode = create,
            EditPermissionCode = edit
        }, context.RequestAborted);

        if (decision.IsAllowed)
            return null;

        context.Items[PermissionAuthorizationConstants.DecisionItemKey] = decision;
        context.Response.Headers.CacheControl = "no-store";
        if (PermissionRequestClassifier.PrefersMachineReadableResponse(context))
        {
            await PermissionAuthorizationResponseWriter.WriteFailureAsync(context, decision);
            return new EmptyResult();
        }

        if (decision.Outcome == PermissionDecisionOutcome.Unavailable)
            return controller.StatusCode(StatusCodes.Status503ServiceUnavailable, PermissionAuthorizationMessages.Unavailable);

        return decision.Outcome == PermissionDecisionOutcome.Unauthenticated || context.User.Identity?.IsAuthenticated != true
            ? controller.Challenge(CookieAuthenticationDefaults.AuthenticationScheme)
            : controller.Forbid(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    public static bool IsAgencyRow(int? rowAgencyId, int? callerAgencyId) =>
        callerAgencyId is > 0 && (rowAgencyId is not > 0 || rowAgencyId == callerAgencyId);

    private static int? ParseId(StringValues values) => values.Count == 1 ? ParseId(values[0], allowZero: true) : null;

    private static int? ParseId(string? value, bool allowZero) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && (allowZero || id > 0)
            ? id
            : null;
}
