using System.Text.Encodings.Web;
using InsuranceSys.Application.Constants;
using InsuranceSys.Application.DTO;
using Microsoft.AspNetCore.Html;

namespace Insurancesys.web.Helper;

/// <summary>
/// Writes safely encoded grid capability attributes for an opted-in table.
/// </summary>
public static class GridPermissionHtml
{
    /// <summary>
    /// Returns the protected-grid marker and exact true or false capability attributes.
    /// A missing projection fails closed.
    /// </summary>
    public static IHtmlContent Attributes(PageGridCapabilityProjection? projection)
    {
        var canEdit = projection?.CanEdit == true;
        var canDelete = projection?.CanDelete == true;
        var encoder = HtmlEncoder.Default;
        var html =
            encoder.Encode(PermissionGridConstants.ProtectedAttributeName)
            + "=\""
            + encoder.Encode(PermissionGridConstants.ProtectedAttributeTrueValue)
            + "\" "
            + encoder.Encode(PermissionGridConstants.CanEditAttributeName)
            + "=\""
            + encoder.Encode(canEdit
                ? PermissionGridConstants.EnabledAttributeValue
                : PermissionGridConstants.DisabledAttributeValue)
            + "\" "
            + encoder.Encode(PermissionGridConstants.CanDeleteAttributeName)
            + "=\""
            + encoder.Encode(canDelete
                ? PermissionGridConstants.EnabledAttributeValue
                : PermissionGridConstants.DisabledAttributeValue)
            + "\"";

        return new HtmlString(html);
    }
}
