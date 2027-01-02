(function ($) {
	"use strict";

	var grid = "#dt_leads";
	var columns;
	var convertedMode;
	var actionPending = false;
	var companyRequest;

	function formatLeadDate(data) {
		return data && data !== "NA" && moment(data).isValid()
			? moment(data).format("MM/DD/YYYY hh:mm A")
			: "NA";
	}

	function isConvertedMode() {
		return $("#ddlLeadList").val() === "1";
	}

	function button(action, title, icon, id) {
		return '<button type="button" class="btn btn-sm btn-icon btn-light-primary mr-2 js-lead-action"' +
			' data-action="' + action + '" data-lead-id="' + id + '" title="' + title + '" aria-label="' + title + '">' +
			'<i class="' + icon + '"></i></button>';
	}

	function getCapabilities() {
		var base = InsGridPermissions.readCapabilities(grid);
		var table = document.querySelector(grid);
		var valid = base.optedIn === true && base.setupValid === true;
		return {
			canEdit: valid && base.canEdit === true,
			canDelete: valid && base.canDelete === true,
			canAssign: valid && table.getAttribute("data-lead-can-assign") === "true",
			canConvert: valid && table.getAttribute("data-lead-can-convert") === "true"
		};
	}

	function buildColumns() {
		var caps = getCapabilities();
		var text = $.fn.dataTable.render.text();
		return [
			{ data: "FirstName", bSortable: true, render: text },
			{ data: "LastName", bSortable: true, render: text },
			{ data: "PhoneNumber", bSortable: false, render: text },
			{ data: "PolicyType", bSortable: false, render: text },
			{ data: "InquiryDate", bSortable: true, render: formatLeadDate },
			{ data: "NextFollowUpDate", bSortable: true, render: formatLeadDate },
			{ data: "LeadStatus", bSortable: false, render: text },
			{
				title: "Actions",
				bSortable: false,
				bVisible: !convertedMode && (caps.canEdit || caps.canDelete || caps.canAssign || caps.canConvert),
				defaultContent: "",
				className: "text-center",
				render: function (data, type, row) {
					var id = row.LeadID;
					if (isConvertedMode() || row.IsConverted !== false || !Number.isSafeInteger(id) || id <= 0)
						return "";

					var standard = InsGridPermissions.renderActions(grid, row, {
						edit: function () {
							return InsGridPermissions.buildEditLink(globalvar.editUrl.replace(/0$/, String(id)), "Edit lead");
						},
						delete: function () { return button("delete", "Delete lead", "flaticon-delete", id); }
					});
					if (caps.canAssign)
						standard += button("assign", "Assign lead", "fas fa-user-tag", id);
					if (caps.canConvert)
						standard += button("convert", "Convert to customer", "fas fa-user-plus", id);
					return standard;
				}
			}
		];
	}

	function loadLeads() {
		var converted = isConvertedMode();
		if (!columns || converted !== convertedMode) {
			convertedMode = converted;
			columns = buildColumns();
		}
		LoadGridData({
			searchSelector: "#txtSearch",
			tableId: grid,
			url: globalvar.listingURL,
			columns: columns,
			permissionGrid: true,
			extraParams: [
				{ name: "searchText", value: $("#txtSearch").val() },
				{ name: "leadListMode", value: converted ? "1" : "0" }
			]
		});
	}

	function showRequestFailure(xhr) {
		if (xhr.status === 404 || xhr.status === 409) {
			toastr.warning("The lead is no longer available for this action. The list will refresh.");
			loadLeads();
		} else if (xhr.status === 400) {
			toastr.error("The request was rejected. Reload the page and check your selection.");
		} else if (xhr.status === 500) {
			toastr.error("The lead operation could not be completed.");
		} else {
			InsGridPermissions.handleFailure(grid, xhr);
			if (xhr.status === 403)
				loadLeads();
		}
	}

	function postLead(url, data) {
		return $.ajax({
			type: "POST",
			url: url,
			data: data,
			dataType: "json",
			headers: { RequestVerificationToken: $('input[name="__RequestVerificationToken"]').val() }
		}).fail(showRequestFailure);
	}

	function assignLead(id) {
		return $.ajax({
			url: globalvar.assignmentOptionsUrl,
			type: "GET",
			data: { leadId: id },
			dataType: "json"
		}).fail(showRequestFailure).then(function (response) {
			var select = document.createElement("select");
			select.className = "form-control";
			select.setAttribute("aria-label", "Assigned To");
			select.add(new Option("Select an employee", ""));
			response.options.forEach(function (option) {
				select.add(new Option(option.text, option.value, false, option.selected === true));
			});
			if (!response.options.length) {
				toastr.info("There are no eligible employees to assign.");
				return;
			}
			return Swal.fire({
				title: "Assign lead",
				html: select,
				showCancelButton: true,
				confirmButtonText: "Assign",
				preConfirm: function () {
					if (!select.value) {
						Swal.showValidationMessage("Select an employee.");
						return false;
					}
					return select.value;
				}
			}).then(function (result) {
				if (!result.value)
					return;
				return postLead(globalvar.assignUrl, {
					leadId: id,
					assignedTo: result.value,
					assignmentTicket: response.assignmentTicket
				}).then(function (saved) {
					if (saved.changed === true) {
						toastr.success("Lead assigned.");
						loadLeads();
					} else if (saved.changed === false) {
						toastr.info("The lead assignment is unchanged.");
					}
				});
			});
		});
	}

	function convertLead(id) {
		return Swal.fire({
			icon: "question",
			title: "Convert to customer?",
			text: "This lead will be converted to a customer using its saved information.",
			showCancelButton: true,
			confirmButtonText: "Convert"
		}).then(function (result) {
			if (!result.value)
				return;
			return postLead(globalvar.convertUrl, { leadId: id }).then(function (response) {
				if (response.success !== true && response.alreadyConverted !== true) {
					toastr.error("The lead operation could not be completed.");
					return;
				}
				loadLeads();
				if (InsGridPermissions.isSafeRelativeUrl(response.customerUrl)) {
					return Swal.fire({
						icon: response.success === true ? "success" : "info",
						title: response.message,
						confirmButtonText: "View customer",
						showCancelButton: true,
						cancelButtonText: "Stay in My Leads"
					}).then(function (choice) {
						if (choice.value)
							window.location.assign(response.customerUrl);
					});
				}
				if (response.success === true)
					toastr.success(response.message);
				else
					toastr.info(response.message);
			});
		});
	}

	function runAction() {
		var id = Number(this.getAttribute("data-lead-id"));
		var action = this.getAttribute("data-action");
		var caps = getCapabilities();
		if (actionPending || isConvertedMode() || !Number.isSafeInteger(id) || id <= 0)
			return;

		var pending;
		if (action === "delete" && caps.canDelete) {
			pending = InsGridPermissions.deleteRow({
				tableSelector: grid, id: id, controllerName: "Lead", recordLabel: "Lead", recheckViewOnForbidden: true
			});
		} else if (action === "assign" && caps.canAssign) {
			pending = assignLead(id);
		} else if (action === "convert" && caps.canConvert) {
			pending = convertLead(id);
		} else {
			return;
		}

		actionPending = true;
		Promise.resolve(pending).then(function (deleted) {
			// The shared delete path reloads the page after its success notification.
			actionPending = action === "delete" && deleted === true;
		}, function () { actionPending = false; });
	}

	function refreshCompanies() {
		if (companyRequest)
			companyRequest.abort();
		var typeId = this.value;
		var $target = $("#drpCompanyID");
		$target.empty().append(new Option("Select", "")).selectpicker("refresh");
		if (!typeId)
			return;

		companyRequest = $.ajax({
			type: "POST",
			url: globalvar.companiesUrl,
			dataType: "json",
			data: { insuranceTypeId: typeId }
		}).done(function (options) {
			options.forEach(function (option) {
				$target.append(new Option(option.text, option.value));
			});
			$target.selectpicker("refresh");
		}).fail(function (xhr, status) {
			if (status === "abort")
				return;
			if (xhr.status === 401)
				toastr.error("Your session has expired. Sign in and reload the form.");
			else if (xhr.status === 403)
				toastr.error("You no longer have permission to load companies for this form.");
			else if (xhr.status === 503)
				toastr.error("Permission lookup is temporarily unavailable. Reload the form.");
			else
				toastr.error("Companies could not be loaded.");
		});
	}

	$(function () {
		if (globalvar.IsformView) {
			$("#drpPolicyTypeID").off("change.leads").on("change.leads", refreshCompanies);
		} else {
			$("#ddlLeadList").off("change.leads").on("change.leads", loadLeads);
			$(document).off("click.leads", ".js-lead-action").on("click.leads", ".js-lead-action", runAction);
			loadLeads();
		}
		var count = parseInt(globalvar.rowsaffected, 10);
		if (count > 0)
			toastr.success(globalvar.tostarMsg);
		else if (count === 0)
			toastr.error(globalvar.tostarMsg);
	});
})(jQuery);
