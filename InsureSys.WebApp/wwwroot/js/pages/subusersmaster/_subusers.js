function encodeSubUserText(value) {
    return String(value == null ? "" : value)
        .replace(/&/g, "&amp;")
        .replace(/"/g, "&quot;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;");
}

function isAssignmentLookupFailed(row) {
    return row && (row.AssignmentLookupFailed === true || row.AssignmentLookupFailed === "True" || row.AssignmentLookupFailed === "true");
}

const columnsConfig = [
    { data: "UserName", bSortable: true },
    {
        data: "AssignedRoleDisplay",
        bSortable: false,
        bSearchable: false,
        defaultContent: "",
        render: function (data, type, full) {
            if (isAssignmentLookupFailed(full) || data === "Unavailable")
                return '<span class="label font-weight-bold label-lg label-light-danger label-inline">Unavailable</span>';

            var roleName = data == null || data === "" || data === "NA" ? "Unassigned" : String(data);
            if (roleName === "Unassigned")
                return '<span class="label font-weight-bold label-lg label-light-secondary label-inline text-muted">Unassigned</span>';

            var encoded = encodeSubUserText(roleName);
            var inactive = full && (full.AssignedRoleIsActive === false || full.AssignedRoleIsActive === "False" || full.AssignedRoleIsActive === "false");
            if (inactive || roleName.indexOf("(Inactive)") >= 0)
                return '<span class="label font-weight-bold label-lg label-light-warning label-inline">' + encoded + "</span>";

            return encoded;
        }
    },
    { data: "FirstName", bSortable: true },
    { data: "MiddleName", bSortable: true },
    { data: "LastName", bSortable: true },
    { data: "Email", bSortable: true },
    {
        data: "IsActive",
        bSortable: true,
        defaultContent: "",
        className: "text-center",
        render: function (data) {
            if (!data)
                return '<span class="label font-weight-bold label-lg label-light-danger label-inline">Inactive</span>';
            return '<span class="label font-weight-bold label-lg label-light-primary label-inline">Active</span>';
        }
    },
    {
        title: "Actions",
        bSortable: false,
        width: "220px",
        defaultContent: "",
        className: "text-center",
        render: function (data, type, full) {
            let id = Number.parseInt(full.UserId, 10);
            var viewPermissions = '<a href="/SubUsers/ViewPermissions/' + id + '" class="btn btn-sm btn-icon btn-lg-light btn-text-primary btn-hover-light-primary mr-3" title="View Permissions" aria-label="View Permissions">' +
                '<i class="flaticon-eye"></i>' +
                "</a>";
            var canCustomize = full && (full.CanCustomizePermissions === true || full.CanCustomizePermissions === "True" || full.CanCustomizePermissions === "true");
            var customizePermissions = canCustomize
                ? '<a href="/SubUsers/CustomizePermissions/' + id + '" class="btn btn-sm btn-icon btn-lg-light btn-text-primary btn-hover-light-primary mr-3" title="Customize Permissions" aria-label="Customize Permissions">' +
                    '<i class="flaticon2-shield"></i>' +
                    "</a>"
                : "";

            if (isAssignmentLookupFailed(full))
                return '<span class="text-muted">Unavailable</span>';

            return '<a href="/SubUsers/Edit/' + id + '" class="btn btn-sm btn-icon btn-lg-light btn-text-primary btn-hover-light-primary mr-3" title="Edit">' +
                '<i class="flaticon-edit"></i>' +
                "</a>" +
                viewPermissions +
                customizePermissions +
                '<a href="javascript:;" class="btn btn-sm btn-icon btn-lg-light btn-text-danger btn-hover-light-danger" title="Delete" ' +
                'onclick="confirmSubUserDelete(' + id + ')">' +
                '<i class="flaticon-delete"></i>' +
                "</a>";
        }
    }
];

$(function () {        
    if (!globalvar.IsformView) {
        initDataTable();
        $("#txtSearch").on("keyup", function () {
            initDataTable();
        });
    }
    else if (globalvar.IsformView && globalvar.IsEditMode=='False') {
        (function () {
            const $form = $("#frmSubUser");
            if (!$form.length) return;

            let $pwd = $form.find("input[name='Password']");
            let $cpwd = $form.find("input[name='ConfirmPassword']");

            if ($pwd.length) {
                $pwd.attr("data-val", "true");
                $pwd.attr("data-val-required", "Enter password");
            }
            if ($cpwd.length) {
                $cpwd.attr("data-val", "true");
                $cpwd.attr("data-val-required", "Re-enter password");
            }

            $form.removeData("validator")
                .removeData("unobtrusiveValidation");

            $.validator.unobtrusive.parse($form);
        })();
    }

    if (globalvar.IsformView) {
        bindAssignedRoleConfirmation();
        if ($("#drpAssignedRoleId").length && typeof $("#drpAssignedRoleId").selectpicker === "function")
            $("#drpAssignedRoleId").selectpicker("refresh");
    }

    if (Number.parseInt(globalvar.rowsaffected) > 0)
        toastr.success(globalvar.tostarMsg);
    else if (Number.parseInt(globalvar.rowsaffected) === 0 && globalvar.tostarMsg)
        toastr.error(globalvar.tostarMsg);
});

function initDataTable() {
    LoadGridData({
        tableId: "#dt_subusers",
        url: globalvar.listingURL,
        columns: columnsConfig,
        extraParams: [{ name: "searchText", value: $("#txtSearch").val() }]
    });
}

function bindAssignedRoleConfirmation() {
    var $form = $("#frmSubUser");
    if (!$form.length)
        return;

    $form.off("submit.assignedRole").on("submit.assignedRole", function (event) {
        if ($form.data("assignment-confirmed") === true)
            return true;

        if (String(globalvar.IsEditMode) !== "True" || String(globalvar.assignmentLookupFailed) === "True")
            return true;

        var originalId = String(globalvar.originalAssignedRoleId || "");
        var selectedId = String($("#drpAssignedRoleId").val() || "");
        if (originalId === selectedId)
            return true;

        event.preventDefault();
        var employeeName = encodeSubUserText(globalvar.employeeDisplayName || "this employee");
        var originalName = encodeSubUserText(globalvar.originalAssignedRoleName || "Unassigned");
        var selectedName = encodeSubUserText($("#drpAssignedRoleId option:selected").text() || "Unassigned");
        var isRemoval = originalId !== "" && selectedId === "";
        var overrideCount = Number.parseInt(globalvar.overrideCount || "0", 10) || 0;
        var overrideNote = overrideCount > 0
            ? (isRemoval
                ? " This also removes " + overrideCount + " permission override(s). A later assignment starts with inheritance only."
                : " This employee has " + overrideCount + " permission override(s). The default is to clear them. You can retain selected exceptions after this confirmation.")
            : "";

        Swal.fire({
            title: isRemoval ? "Remove Role?" : "Change Role?",
            html: (isRemoval
                ? "Remove the assigned role <strong>" + originalName + "</strong> from <strong>" + employeeName + "</strong>? A role can be assigned later."
                : "Change the assigned role for <strong>" + employeeName + "</strong> from <strong>" + originalName + "</strong> to <strong>" + selectedName + "</strong>?") + overrideNote,
            icon: "warning",
            showCancelButton: true,
            showDenyButton: !isRemoval && overrideCount > 0,
            confirmButtonText: isRemoval ? "Yes, Remove Role" : "Yes, Change Role and Clear Overrides",
            denyButtonText: "Retain selected overrides",
            cancelButtonText: "Cancel"
        }).then(function (result) {
            if (result.isDenied) {
                var retained = window.prompt("Enter the permission codes to retain, separated by commas.", String(globalvar.storedOverrideCodes || ""));
                if (retained == null)
                    return;
                $("#ClearOverrides").val("false");
                $("#RetainedOverrideCodes").val(retained);
                $form.data("assignment-confirmed", true);
                $form.trigger("submit");
                return;
            }
            if (!result.value)
                return;
            $("#ClearOverrides").val("true");
            $("#RetainedOverrideCodes").val("");
            $form.data("assignment-confirmed", true);
            $form.trigger("submit");
        });

        return false;
    });
}

function confirmSubUserDelete(id) {
    Swal.fire({
        title: globalconst.deleteConfirmMsg,
        text: globalconst.deleteConscentMsg,
        icon: "warning",
        showCancelButton: true,
        cancelButtonText: globalconst.cancelBtnTitle,
        confirmButtonText: globalconst.cancelBtnInnerText
    }).then(function (result) {
        if (!result.value)
            return;

        $.ajax({
            type: "DELETE",
            url: "/SubUsers/Delete?Id=" + encodeURIComponent(id),
            contentType: "application/json; charset=utf-8",
            success: function (response) {
                if (response && response.success) {
                    Swal.fire({
                        position: "top-right",
                        icon: "success",
                        title: "User " + globalconst.deleteSuccessMsg,
                        showConfirmButton: false
                    });
                    setTimeout(function () {
                        window.location.reload();
                    }, 1500);
                    return;
                }

                var message = response && response.message ? response.message : "Unable to delete the user.";
                toastr.error(message);
                if (response && response.employeeDeleted)
                    retrySubUserAssignmentCleanup(id);
            },
            error: function () {
                toastr.error("Unable to delete the user.");
            }
        });
    });
}

function retrySubUserAssignmentCleanup(id) {
    var token = $('input[name="__RequestVerificationToken"]').val();
    $.ajax({
        type: "POST",
        url: "/SubUsers/RetryAssignmentCleanup",
        data: { id: id },
        headers: { RequestVerificationToken: token },
        success: function (response) {
            if (response && response.success) {
                toastr.success("The leftover role assignment was removed.");
                window.location.reload();
                return;
            }
            toastr.error(response && response.message ? response.message : "Unable to remove the leftover role assignment.");
        }
    });
}
