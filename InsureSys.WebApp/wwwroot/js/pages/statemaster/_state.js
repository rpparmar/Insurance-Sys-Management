const stateColumnsConfig = [
    { data: "StateName", bSortable: true },
    { data: "StateCode", bSortable: true },
    { data: "CountryName", bSortable: true },
    {
        data: "CreatedOn",
        bSortable: true,
        render: function (data) { return data ? moment(data).format("MM/DD/YYYY hh:mm A") : ""; }
    },
    {
        data: "UpdatedOn",
        bSortable: true,
        render: function (data) { return data ? moment(data).format("MM/DD/YYYY hh:mm A") : ""; }
    },
    {
        data: "IsActive",
        bSortable: true,
        className: "text-center",
        render: function (data) {
            return data
                ? '<span class="label font-weight-bold label-lg label-light-primary label-inline">Active</span>'
                : '<span class="label font-weight-bold label-lg label-light-danger label-inline">Inactive</span>';
        }
    },
    {
        title: "Actions",
        bSortable: false,
        width: "170px",
        className: "text-center",
        render: function (data, type, row) {
            const id = Number(row.StateID);
            if (!window.InsGridPermissions || !Number.isSafeInteger(id) || id <= 0) {
                return "";
            }

            return InsGridPermissions.renderActions("#dt_state", row, {
                edit: function () {
                    return InsGridPermissions.buildEditLink("/States/Edit/" + encodeURIComponent(id), "Edit");
                },
                delete: function () {
                    return '<button type="button" class="btn btn-sm btn-icon btn-lg-light btn-text-danger btn-hover-light-danger js-protected-state-delete" data-id="' +
                        InsGridPermissions.encodeText(id) + '" title="Delete" aria-label="Delete"><i class="flaticon-delete"></i></button>';
                }
            });
        }
    }
];

$(function () {
    if (globalvar.IsformView && window.InsGridPermissions) {
        InsGridPermissions.bindMasterRemoteValidation("#frmStateMaster");
    }

    if (!globalvar.IsformView) {
        initStateDataTable();
        $(document).on("click", ".js-protected-state-delete", function () {
            InsGridPermissions.deleteRow({
                tableSelector: "#dt_state",
                id: Number($(this).attr("data-id")),
                controllerName: "State",
                recordLabel: "State",
                recheckViewOnForbidden: true
            });
        });
    }
    if (parseInt(globalvar.rowsaffected) > 0) {
        toastr.success(globalvar.tostarMsg);
    } else if (parseInt(globalvar.rowsaffected) === 0) {
        toastr.error(globalvar.tostarMsg);
    }
});

function initStateDataTable() {
    LoadGridData({
        searchSelector: "#txtSearch",
        tableId: "#dt_state",
        url: globalvar.listingURL,
        columns: stateColumnsConfig,
        extraParams: [{ name: "searchText", value: $("#txtSearch").val() }],
        permissionGrid: true
    });
}
