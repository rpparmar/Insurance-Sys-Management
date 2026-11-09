const columnsConfig = [
	{
		data: "FirstName",
		bSortable: true,
	},
	{
		data: "LastName",
		bSortable: true,
	},
	{
		data: "Email",
		bSortable: true,
	},
	{
		data: "Phone",
		bSortable: false,
	},	
	{
		data: "DOB",
		bSortable: true,
		render: function (data, type, row) {
			// Check if data is a valid date
			if (!data || data === 'NA' || !moment(data).isValid()) {
				return 'NA';
			}
			return moment(data).format("YYYY/MM/DD");
		}
	},	
	{
		data: "PolicyCount",
		title: 'No Of Policies',
		bSortable: true,		
		className: "text-right",
		defaultContent: "0",
		render: function (data, type, full) {
			var count = data != null && data !== '' ? parseInt(data, 10) : (full.PolicyCount != null ? parseInt(full.PolicyCount, 10) : (full.policyCount != null ? parseInt(full.policyCount, 10) : 0));
			if (isNaN(count)) count = 0;
			var cid = full.EncryptedCustomerId || full.encryptedCustomerId;
			if (!cid) {
				return '<span class="text-muted">' + count + '</span>';
			}
			return '<a href="/Customer/Policies?cid=' + encodeURIComponent(cid) + '" class="font-weight-bold text-primary">' + count + '</a>';
		}
	},
	{
		data: "IsActive",
		title: "Status",
		bSortable: true,
		defaultContent: "",
		className: "text-center",
		render: function (data) {
			return customerStatusBadge(data);
		}
	},
	{
		title: 'Actions',
		bSortable: false,
		width: '220px',
		defaultContent: "",
		className: "text-center"
		, render: function (data, type, full, meta) {
			var editRef = full.EncryptedCustomerId || full.encryptedCustomerId || '';
			var editHref = editRef ? '/Customer/Edit/' + encodeURIComponent(editRef) : '#';
			return customerStatusAction(full.IsActive, editRef) +
				'<a href="' + editHref + '" class="btn btn-sm btn-icon btn-lg-light btn-text-primary btn-hover-light-primary mr-3">' +
				'<i class="flaticon-edit"></i>' +
				'</a>' +
				'<a href="javascript:;" class="btn btn-sm btn-icon btn-lg-light btn-text-danger btn-hover-light-danger" ' +
				'onclick=\'DeleteConfirmationWithTypeDelete(' + JSON.stringify(editRef) + ', "Customer", "Customer")\'>' +
				'<i class="flaticon-delete"></i>' +
				'</a>'
				;
		}
	}
];


$(function () {
    if (!globalvar.IsformView) {
        initDataTable();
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
        tableId: "#dt_customers",
        url: globalvar.listingURL,
        columns: columnsConfig,
        extraParams: [
            { name: "searchText", value: $('#txtSearch').val() },
            { name: "statusFilter", value: $('#ddlCustomerStatus').val() || '' }
        ],
		loadingHostSelector: '#dvCustomerListing'
    });
}
$("#txtSearch").on('keyup', function () {
    initDataTable();
});
$("#ddlCustomerStatus").on('change', function () {
    initDataTable();
});

function isCustomerActive(value) {
    return value === true || value === 1 || value === '1' || value === 'True' || value === 'true';
}

function isCustomerInactive(value) {
    return value === false || value === 0 || value === '0' || value === 'False' || value === 'false';
}

function customerStatusBadge(value) {
    if (isCustomerActive(value))
        return '<span class="label font-weight-bold label-lg label-light-primary label-inline">Active</span>';
    if (isCustomerInactive(value))
        return '<span class="label font-weight-bold label-lg label-light-danger label-inline">Inactive</span>';
    return '<span class="text-muted">NA</span>';
}

function encodeCustomerAttr(value) {
    return String(value == null ? '' : value)
        .replace(/&/g, '&amp;')
        .replace(/"/g, '&quot;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;');
}

function customerStatusAction(value, encryptedId) {
    if (!encryptedId || (!isCustomerActive(value) && !isCustomerInactive(value)))
        return '';

    var active = isCustomerActive(value);
    var title = active ? 'Mark inactive' : 'Mark active';
    var icon = active ? 'fas fa-user-slash' : 'fas fa-user-check';
    var tone = active ? 'btn-text-warning' : 'btn-text-success';
    return '<a href="javascript:;" class="btn btn-sm btn-icon btn-lg-light ' + tone + ' mr-3 js-customer-status" ' +
        'data-id="' + encodeCustomerAttr(encryptedId) + '" data-active="' + (active ? '1' : '0') + '" title="' + title + '">' +
        '<i class="' + icon + '"></i>' +
        '</a>';
}

$(document).on('click', '.js-customer-status', function (event) {
    event.preventDefault();
    var $button = $(this);
    var encryptedId = $button.attr('data-id');
    var currentlyActive = $button.attr('data-active') === '1';
    var nextActive = !currentlyActive;
    var title = nextActive ? globalconst.activateRecord : globalconst.deactivateRecord;

    Swal.fire({
        title: title,
        text: '',
        icon: 'warning',
        showCancelButton: true,
        confirmButtonText: 'Yes',
        cancelButtonText: globalconst.cancelBtnTitle
    }).then(function (result) {
        if (!result.value)
            return;

        var token = $('input[name="__RequestVerificationToken"]').val();
        $.ajax({
            type: 'POST',
            url: '/Customer/UpdateStatus',
            data: { id: encryptedId, status: nextActive },
            headers: { 'RequestVerificationToken': token },
            success: function (response) {
                if (response && response.success) {
                    toastr.success(globalconst.statusChangeMsg);
                    initDataTable();
                    return;
                }
                toastr.error((response && response.message) ? response.message : 'Unable to change customer status.');
            },
            error: function () {
                toastr.error('Unable to change customer status.');
            }
        });
    });
});