const countryColumnsConfig = [
    { data: "CountryName", bSortable: true },
    { data: "CountryCode", bSortable: true },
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
            const id = Number(row.CountryID);
            if (!window.InsGridPermissions || !Number.isSafeInteger(id) || id <= 0) {
                return "";
            }

            return InsGridPermissions.renderActions("#dt_country", row, {
                edit: function () {
                    return InsGridPermissions.buildEditLink("/Countries/Edit/" + encodeURIComponent(id), "Edit");
                },
                delete: function () {
                    return '<button type="button" class="btn btn-sm btn-icon btn-lg-light btn-text-danger btn-hover-light-danger js-protected-country-delete" data-id="' +
                        InsGridPermissions.encodeText(id) + '" title="Delete" aria-label="Delete"><i class="flaticon-delete"></i></button>';
                }
            });
        }
    }
];

$(function () {
    if (globalvar.IsformView && window.InsGridPermissions) {
        InsGridPermissions.bindMasterRemoteValidation("#frmCountryMaster");
    }

    if (!globalvar.IsformView) {
        initCountryDataTable();
        $(document).on("click", ".js-protected-country-delete", function () {
            InsGridPermissions.deleteRow({
                tableSelector: "#dt_country",
                id: Number($(this).attr("data-id")),
                controllerName: "Country",
                recordLabel: "Country",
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

function initCountryDataTable() {
    LoadGridData({
        searchSelector: "#txtSearch",
        tableId: "#dt_country",
        url: globalvar.listingURL,
        columns: countryColumnsConfig,
        extraParams: [{ name: "searchText", value: $("#txtSearch").val() }],
        permissionGrid: true
    });
}
