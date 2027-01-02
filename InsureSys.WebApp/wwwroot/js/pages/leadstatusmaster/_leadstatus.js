const columnsConfig = [
    {
        data: "LeadStatus",
        bSortable: true,
    },
    {
        data: "CreatedOn",
        bSortable: true,
        render: function (data, type, row) {
            return data ? moment(data).format("MM/DD/YYYY hh:mm A") : "";
        }
    },
    {
        data: "UpdatedOn",
        bSortable: true,
        render: function (data, type, row) {
            return data ? moment(data).format("MM/DD/YYYY hh:mm A") : "";
        }
    },
    {
        data: "IsActive",
        bSortable: true,
        defaultContent: '',
        className: "text-center",
        render: function (data, type) {
            if (!data)
                return '<span class="label font-weight-bold label-lg label-light-danger label-inline">Inactive</span>';
            else
                return '<span class="label font-weight-bold label-lg label-light-primary label-inline">Active</span>';
        }
    },
    {
        title: 'Actions',
        bSortable: false,
        width: '170px',
        defaultContent: "",
        className: "text-center"
        , render: function (data, type, row) {
            const id = Number(row.LeadStatusID);
            if (!window.InsGridPermissions || !Number.isSafeInteger(id) || id <= 0) {
                return "";
            }

            return InsGridPermissions.renderActions("#dt_leadStatus", row, {
                edit: function () {
                    return InsGridPermissions.buildEditLink("/LeadStatus/Edit/" + encodeURIComponent(id), "Edit");
                },
                delete: function () {
                    return '<button type="button" class="btn btn-sm btn-icon btn-lg-light btn-text-danger btn-hover-light-danger js-protected-leadstatus-delete" data-id="' +
                        InsGridPermissions.encodeText(id) + '" title="Delete" aria-label="Delete"><i class="flaticon-delete"></i></button>';
                }
            });
        }
    }
];

$(function () {
    if (globalvar.IsformView && window.InsGridPermissions) {
        InsGridPermissions.bindMasterRemoteValidation("#frmLeadStatus");
    }

    if (!globalvar.IsformView) {
        initDataTable();
        $(document).on("click", ".js-protected-leadstatus-delete", function () {
            InsGridPermissions.deleteRow({
                tableSelector: "#dt_leadStatus",
                id: Number($(this).attr("data-id")),
                controllerName: "LeadStatus",
                recordLabel: "Lead Status",
                recheckViewOnForbidden: true
            });
        });
    }
    else {
        //additional script to be written for Add/Update form if required
    }
    if (parseInt(globalvar.rowsaffected) > 0)
        toastr.success(globalvar.tostarMsg);
    else if (parseInt(globalvar.rowsaffected) == 0)
        toastr.error(globalvar.tostarMsg);
});
function initDataTable() {
    LoadGridData({
        searchSelector: "#txtSearch",
        tableId: "#dt_leadStatus",
        url: globalvar.listingURL,
        columns: columnsConfig,
        extraParams: [{ name: "searchText", value: $('#txtSearch').val() }],
        permissionGrid: true
    });
}
