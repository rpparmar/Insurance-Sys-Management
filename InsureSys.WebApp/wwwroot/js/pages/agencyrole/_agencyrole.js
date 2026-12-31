function encodeAgencyRoleText(value) {
	return String(value == null ? "" : value)
		.replace(/&/g, "&amp;")
		.replace(/"/g, "&quot;")
		.replace(/</g, "&lt;")
		.replace(/>/g, "&gt;");
}

function isAgencyRoleActive(value) {
	return value === true || value === 1 || value === "1" || value === "True" || value === "true";
}

function isAgencyRoleInactive(value) {
	return value === false || value === 0 || value === "0" || value === "False" || value === "false";
}

function readAgencyRoleVersion(value) {
	if (value == null || value === "" || value === "NA")
		return "";
	return String(value);
}

var agencyRoleLifecycleBusy = false;

const columnsConfig = [
	{
		data: null,
		bSortable: false,
		bSearchable: false,
		className: "text-center",
		width: "80px",
		render: function (data, type, row, meta) {
			var start = meta && meta.settings ? meta.settings._iDisplayStart : 0;
			var index = meta && typeof meta.row === "number" ? meta.row : 0;
			return start + index + 1;
		}
	},
	{
		data: "RoleName",
		bSortable: true,
		render: function (data) {
			if (data == null || data === "" || data === "NA")
				return "NA";
			return encodeAgencyRoleText(data);
		}
	},
	{
		data: "Description",
		bSortable: true,
		className: "agency-role-description",
		render: function (data) {
			if (data == null || data === "" || data === "NA")
				return "NA";
			var encoded = encodeAgencyRoleText(data);
			return '<span title="' + encoded + '">' + encoded + "</span>";
		}
	},
	{
		data: "AssignedEmployees",
		bSortable: false,
		bSearchable: false,
		className: "text-center",
		defaultContent: "0",
		render: function (data) {
			var count = Number.parseInt(data, 10);
			return Number.isNaN(count) ? "0" : String(count);
		}
	},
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
		data: null,
		bSortable: false,
		bSearchable: false,
		width: "260px",
		defaultContent: "",
		className: "text-center agency-role-actions",
		render: function (data, type, full) {
			var roleId = Number.parseInt(full.RoleId, 10);
			if (!roleId)
				return "";

			var html = '<a href="/Roles/Edit/' + roleId + '" class="btn btn-sm btn-icon btn-lg-light btn-text-primary btn-hover-light-primary mr-2" title="Edit">' +
				'<i class="flaticon-edit"></i>' +
				"</a>";

			html += '<a href="/Roles/ManagePermissions/' + roleId + '" class="btn btn-sm btn-icon btn-lg-light btn-text-info btn-hover-light-info mr-2" title="Manage Permissions">' +
				'<i class="fas fa-user-shield"></i>' +
				"</a>";

			html += '<a href="/Roles/Clone/' + roleId + '" class="btn btn-sm btn-icon btn-lg-light btn-text-primary btn-hover-light-primary mr-2" title="Clone Role">' +
				'<i class="fas fa-copy"></i>' +
				"</a>";

			var rowVersion = readAgencyRoleVersion(full.RowVersion);
			if (!rowVersion)
				return html;

			var encodedVersion = encodeAgencyRoleText(rowVersion);
			var encodedName = encodeAgencyRoleText(full.RoleName);
			var assignedCount = Number.parseInt(full.AssignedEmployees, 10);
			if (Number.isNaN(assignedCount) || assignedCount < 0)
				assignedCount = 0;
			if (isAgencyRoleActive(full.IsActive)) {
				html += '<a href="javascript:;" class="btn btn-sm btn-icon btn-lg-light btn-text-warning btn-hover-light-warning mr-2 js-agency-role-status" title="Deactivate" ' +
					'data-id="' + roleId + '" data-active="1" data-next-active="0" data-row-version="' + encodedVersion + '" data-role-name="' + encodedName + '" data-assigned-count="' + assignedCount + '">' +
					'<i class="fas fa-ban"></i>' +
					"</a>";
			} else if (isAgencyRoleInactive(full.IsActive)) {
				html += '<a href="javascript:;" class="btn btn-sm btn-icon btn-lg-light btn-text-success btn-hover-light-success mr-2 js-agency-role-status" title="Activate" ' +
					'data-id="' + roleId + '" data-active="0" data-next-active="1" data-row-version="' + encodedVersion + '" data-role-name="' + encodedName + '" data-assigned-count="' + assignedCount + '">' +
					'<i class="fas fa-check"></i>' +
					"</a>";
			}

			html += '<a href="javascript:;" class="btn btn-sm btn-icon btn-lg-light btn-text-danger btn-hover-light-danger js-agency-role-delete" title="Delete" ' +
				'data-id="' + roleId + '" data-active="' + (isAgencyRoleActive(full.IsActive) ? "1" : "0") + '" data-row-version="' + encodedVersion + '" data-role-name="' + encodedName + '" data-assigned-count="' + assignedCount + '">' +
				'<i class="flaticon-delete"></i>' +
				"</a>";
			return html;
		}
	}
];

$(function () {
	if (!globalvar.IsformView) {
		initDataTable();
		bindAgencyRoleLifecycleActions();
	}

	if (Number.parseInt(globalvar.rowsaffected, 10) > 0)
		toastr.success(globalvar.tostarMsg);
	else if (Number.parseInt(globalvar.rowsaffected, 10) === 0 && globalvar.tostarMsg)
		toastr.error(globalvar.tostarMsg);
});

function initDataTable() {
	LoadGridData({
		searchSelector: "#txtSearch",
		tableId: "#dt_agencyRoles",
		url: globalvar.listingURL,
		columns: columnsConfig,
		extraParams: [{ name: "searchText", value: $("#txtSearch").val() }],
		order: [[1, "asc"]]
	});
}

function bindAgencyRoleLifecycleActions() {
	$(document)
		.off("click.agencyRoleLifecycle")
		.on("click.agencyRoleLifecycle", ".js-agency-role-status", function (event) {
			event.preventDefault();
			confirmAgencyRoleStatusChange($(this));
		})
		.on("click.agencyRoleLifecycle", ".js-agency-role-delete", function (event) {
			event.preventDefault();
			confirmAgencyRoleDelete($(this));
		});
}

function confirmAgencyRoleStatusChange($button) {
	if (agencyRoleLifecycleBusy)
		return;

	var roleId = Number.parseInt($button.attr("data-id"), 10);
	var nextActive = $button.attr("data-next-active") === "1";
	var rowVersion = $button.attr("data-row-version") || "";
	var roleName = $button.attr("data-role-name") || "";
	if (!roleId || !rowVersion)
		return;

	var assignedCount = Number.parseInt($button.attr("data-assigned-count"), 10);
	if (Number.isNaN(assignedCount) || assignedCount < 0)
		assignedCount = 0;

	var title = nextActive ? "Activate Role?" : "Deactivate Role?";
	var message = nextActive
		? 'Are you sure you want to activate the role "' + roleName + '"?'
		: assignedCount > 0
			? 'Are you sure you want to deactivate the role "' + roleName + '"? ' + assignedCount + ' employee assignment(s) will be kept. The inactive role cannot be newly assigned.'
			: 'Are you sure you want to deactivate the role "' + roleName + '"? Its existing configuration will be preserved.';
	var confirmText = nextActive ? "Yes, Activate" : "Yes, Deactivate";

	Swal.fire({
		title: title,
		text: message,
		icon: "warning",
		showCancelButton: true,
		confirmButtonText: confirmText,
		cancelButtonText: "Cancel"
	}).then(function (result) {
		if (!result.value)
			return;
		postAgencyRoleLifecycle("/AgencyRole/SetActive", {
			RoleId: roleId,
			IsActive: nextActive,
			RowVersion: rowVersion
		}, false);
	});
}

function confirmAgencyRoleDelete($button) {
	if (agencyRoleLifecycleBusy)
		return;

	var roleId = Number.parseInt($button.attr("data-id"), 10);
	var rowVersion = $button.attr("data-row-version") || "";
	var roleName = $button.attr("data-role-name") || "";
	var assignedCount = Number.parseInt($button.attr("data-assigned-count"), 10);
	if (Number.isNaN(assignedCount) || assignedCount < 0)
		assignedCount = 0;
	if (!roleId || !rowVersion)
		return;

	Swal.fire({
		title: "Delete Role?",
		text: assignedCount > 0
			? 'The role "' + roleName + '" is assigned to ' + assignedCount + ' employee(s). Reassign or remove those assignments before deleting the role.'
			: 'Are you sure you want to delete the role "' + roleName + '"? This role will be removed from the available roles.',
		icon: "warning",
		showCancelButton: true,
		confirmButtonText: "Yes, Delete",
		cancelButtonText: "Cancel"
	}).then(function (result) {
		if (!result.value)
			return;
		postAgencyRoleLifecycle("/AgencyRole/Delete", {
			RoleId: roleId,
			RowVersion: rowVersion
		}, true);
	});
}

function postAgencyRoleLifecycle(url, payload, afterDelete) {
	if (agencyRoleLifecycleBusy)
		return;

	agencyRoleLifecycleBusy = true;
	var refresh;
	setAgencyRoleActionsDisabled(true);

	var token = $('input[name="__RequestVerificationToken"]').val();
	$.ajax({
		type: "POST",
		url: url,
		data: payload,
		headers: { RequestVerificationToken: token },
		success: function (response) {
			var message = response && response.message ? response.message : "Unable to update the role status.";
			if (response && response.success) {
				toastr.success(message);
				refreshAgencyRoleGrid(afterDelete);
				refresh = LoadGridData.whenSettled("#dt_agencyRoles");
				return;
			}

			toastr.error(message);
			refreshAgencyRoleGrid(false);
			refresh = LoadGridData.whenSettled("#dt_agencyRoles");
		},
		error: function () {
			toastr.error(afterDelete ? "Unable to delete the role." : "Unable to update the role status.");
		},
		complete: function () {
			Promise.resolve(refresh).then(function () {
				agencyRoleLifecycleBusy = false;
				setAgencyRoleActionsDisabled(false);
			});
		}
	});
}

function setAgencyRoleActionsDisabled(isDisabled) {
	$("#dt_agencyRoles .js-agency-role-status, #dt_agencyRoles .js-agency-role-delete")
		.toggleClass("disabled", !!isDisabled)
		.attr("aria-disabled", isDisabled ? "true" : "false");
}

function refreshAgencyRoleGrid(afterDelete) {
	var $table = $("#dt_agencyRoles");
	if (!$.fn.DataTable.isDataTable($table)) {
		initDataTable();
		return;
	}

	var table = $table.DataTable();
	if (afterDelete) {
		var info = table.page.info();
		var rowsOnPage = info.end - info.start;
		if (rowsOnPage <= 1 && info.page > 0) {
			table.page(info.page - 1).draw(false);
			return;
		}
	}

	if (table.ajax && typeof table.ajax.reload === "function")
		table.ajax.reload(null, false);
	else
		table.draw(false);
}
