const columnsConfig = [
    {
        data: "InsuranceType",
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
            const id = Number(row.InsuranceTypeId);
            if (!window.InsGridPermissions || !Number.isSafeInteger(id) || id <= 0) {
                return "";
            }

            return InsGridPermissions.renderActions("#dt_insurancetype", row, {
                edit: function () {
                    return InsGridPermissions.buildEditLink("/InsuranceType/Edit/" + encodeURIComponent(id), "Edit");
                },
                delete: function () {
                    return '<button type="button" class="btn btn-sm btn-icon btn-lg-light btn-text-danger btn-hover-light-danger js-protected-insurancetype-delete" data-id="' +
                        InsGridPermissions.encodeText(id) + '" title="Delete" aria-label="Delete"><i class="flaticon-delete"></i></button>';
                }
            });
        }
    }
];

$(function () {
    if (globalvar.IsformView && window.InsGridPermissions) {
        InsGridPermissions.bindMasterRemoteValidation("#frmInsuranceTypeMaster");
    }

    if (!globalvar.IsformView) {
        initDataTable();
        $(document).on("click", ".js-protected-insurancetype-delete", function () {
            InsGridPermissions.deleteRow({
                tableSelector: "#dt_insurancetype",
                id: Number($(this).attr("data-id")),
                controllerName: "InsuranceType",
                recordLabel: "Insurance Type",
                recheckViewOnForbidden: true
            });
        });
    }
    else {
        bindInsuranceTypeIconPreview();
        SetIDs();
    }
    if (parseInt(globalvar.rowsaffected) > 0)
        toastr.success(globalvar.tostarMsg);
    else if (parseInt(globalvar.rowsaffected) == 0)
        toastr.error(globalvar.tostarMsg);
});
function initDataTable() {
    LoadGridData({
        searchSelector: "#txtSearch",
        tableId: "#dt_insurancetype",
        url: globalvar.listingURL,
        columns: columnsConfig,
        extraParams: [{ name: "searchText", value: $('#txtSearch').val() }],
        permissionGrid: true
    });
}
function SetIDs() {    
    const companyIds = $('#drpCompanies').val() || [];
    $('#AssociationWithCompanyIDs').val(companyIds.join(','));
}

function bindInsuranceTypeIconPreview() {
    var $icon = $('#drpIconClass');
    var $preview = $('.insurance-type-icon-preview i');
    if (!$icon.length || !$preview.length) {
        return;
    }

    var applyPreview = function () {
        var cls = $icon.val() || 'fas fa-file-alt';
        $preview.attr('class', cls);
    };

    $icon.on('changed.bs.select change', applyPreview);
    applyPreview();
}
