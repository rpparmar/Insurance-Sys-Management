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
			data: "PhoneNumber",
			bSortable: false,			
		},
		{
			data: "CompanyName",
			bSortable: false,			
		},
		{
			data: "PolicyType",
			bSortable: false,			
		},
		{
			data: "InquiryDate",
			bSortable: true,			
			render: function (data, type, row) {				
				// Check if data is a valid date
				if (!data || data === 'NA' || !moment(data).isValid()) {
					return 'NA';
				}
				return moment(data).format("MM/DD/YYYY hh:mm A");
			}
		},
		{
			data: "NextFollowUpDate",
			bSortable: true,
			render: function (data, type, row) {				
				// Check if data is a valid date
				if (!data || data === 'NA' || !moment(data).isValid()) {
					return 'NA';
				}
				return moment(data).format("MM/DD/YYYY hh:mm A");
			}
		},
		{
			data: "LeadSource",
			bSortable: false,			
		},		
		{
			data: "LeadStatus",
			bSortable: false,			
		},
		{
			data: "ConvertedCustomerID",
			title: "Status",
			bSortable: false,
			width: "110px",
			className: "text-center",
			render: function (data, type, row) {
				if (!isConvertedRow(row))
					return "";
				return '<span class="label font-weight-bold label-lg label-light-success label-inline">Converted</span>';
			}
		},
		{			
			title: 'Actions',
			bSortable: false,
			width: '220px',
			defaultContent: "",
			className: "text-center"
			, render: function (data, type, full, meta) {				
				let leadId = parseInt(full.LeadID, 10);
				return leadConversionAction(full, leadId) +
					'<a href="/Leads/Edit/' + leadId +'" class="btn btn-sm btn-icon btn-lg-light btn-text-primary btn-hover-light-primary mr-3">' +
					'<i class="flaticon-edit"></i>' +
					'</a>'+
					'<a href="javascript:;" class="btn btn-sm btn-icon btn-lg-light btn-text-danger btn-hover-light-danger" ' +
					'onclick="DeleteConfirmationWithTypeDelete(' + leadId + ',\'Lead\',\'Lead\')">' +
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
		tableId: "#dt_leads",
		url: globalvar.listingURL,
		columns: columnsConfig,
		extraParams: [
			{ name: "searchText", value: $('#txtSearch').val() }
			//,{ name: "StatusId", value: 'active' } //extra parameter
		]
	});
}

$("#txtSearch").on('keyup', function () {
	initDataTable();
});
$("#drpPolicyTypeID").on('change', function () {	
	bindDropdownByDependency({
		sourceSelector: this,
		targetSelector: "#drpCompanyID",
		endpointUrl: "/Lead/GetCompaniesByPolicyType",
		paramName: "insuranceTypeId",
		includeDefaultOption: true,
		defaultOptionText: 'Select',
		useSelectPicker: true
	});
});

function isPositiveConvertedId(value) {
	if (value === null || value === undefined || value === "NA" || value === "")
		return false;
	var parsed = parseInt(value, 10);
	return !isNaN(parsed) && parsed > 0;
}

function hasCustomerToken(value) {
	return !!value && value !== "NA" && String(value).trim() !== "";
}

function leadConversionAction(row, leadId) {
	if (!globalvar.canConvertLead)
		return "";

	var token = row.EncryptedCustomerId || row.encryptedCustomerId;
	if (isConvertedRow(row)) {
		return '<a href="/Customer/Edit/' + encodeURIComponent(token) + '" class="btn btn-sm btn-icon btn-lg-light btn-text-primary btn-hover-light-primary mr-3" title="View customer" aria-label="View customer">' +
			'<i class="fas fa-user-check"></i>' +
			'</a>';
	}

	return '<a href="javascript:;" class="btn btn-sm btn-icon btn-lg-light btn-text-success btn-hover-light-success mr-3 js-lead-convert" data-lead-id="' + leadId + '" title="Convert to customer" aria-label="Convert to customer">' +
		'<i class="fas fa-user-plus"></i>' +
		'</a>';
}

function isConvertedRow(row) {
	var token = row.EncryptedCustomerId || row.encryptedCustomerId;
	return isPositiveConvertedId(row.ConvertedCustomerID) && hasCustomerToken(token);
}

$(document).on("click", ".js-lead-convert", function (event) {
	event.preventDefault();
	var leadId = $(this).attr("data-lead-id");
	Swal.fire({
		icon: "question",
		title: "Convert to customer?",
		html: "This lead will be converted to a customer using the available information. You can review and update the customer afterwards.",
		showCancelButton: true,
		confirmButtonText: "Convert",
		cancelButtonText: "Cancel",
		confirmButtonColor: "#1BC5BD"
	}).then(function (result) {
		if (!result.value)
			return;

		var token = $('input[name="__RequestVerificationToken"]').val();
		$.ajax({
			type: "POST",
			url: "/Lead/ConvertToCustomer",
			data: { leadId: leadId },
			headers: { "RequestVerificationToken": token },
			success: function (response) {
				if (response && response.success === true) {
					Swal.fire({
						position: "top-right",
						icon: "success",
						title: response.message,
						showConfirmButton: false,
						timer: 2000
					});
					initDataTable();
					return;
				}

				if (response && response.success === false && typeof response.encryptedCustomerId === "string" && response.encryptedCustomerId !== "") {
					Swal.fire({
						icon: "info",
						title: "Already converted",
						text: response.message,
						confirmButtonText: "View customer"
					}).then(function (dialogResult) {
						if (dialogResult.value)
							window.location.href = "/Customer/Edit/" + encodeURIComponent(response.encryptedCustomerId);
					});
					return;
				}

				Swal.fire({
					position: "top-right",
					icon: "error",
					title: (response && response.message) ? response.message : "Conversion failed. Please try again.",
					showConfirmButton: false,
					timer: 2000
				});
			},
			error: function () {
				Swal.fire({
					position: "top-right",
					icon: "error",
					title: "Conversion failed. Please try again.",
					showConfirmButton: false,
					timer: 2000
				});
			}
		});
	});
});


