function encodeAgencyRoleText(value) {
	return String(value == null ? "" : value)
		.replace(/&/g, "&amp;")
		.replace(/"/g, "&quot;")
		.replace(/</g, "&lt;")
		.replace(/>/g, "&gt;");
}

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
		width: "80px",
		defaultContent: "",
		className: "text-center",
		render: function (data, type, full) {
			var roleId = Number.parseInt(full.RoleId, 10);
			if (!roleId)
				return "";
			return '<a href="/Roles/Edit/' + roleId + '" class="btn btn-sm btn-icon btn-lg-light btn-text-primary btn-hover-light-primary" title="Edit">' +
				'<i class="flaticon-edit"></i>' +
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

	if (Number.parseInt(globalvar.rowsaffected, 10) > 0)
		toastr.success(globalvar.tostarMsg);
	else if (Number.parseInt(globalvar.rowsaffected, 10) === 0 && globalvar.tostarMsg)
		toastr.error(globalvar.tostarMsg);
});

function initDataTable() {
	LoadGridData({
		tableId: "#dt_agencyRoles",
		url: globalvar.listingURL,
		columns: columnsConfig,
		extraParams: [{ name: "searchText", value: $("#txtSearch").val() }],
		order: [[1, "asc"]]
	});
}
