function encodeAgencyRoleText(value) {
	return String(value == null ? "" : value)
		.replace(/&/g, "&amp;")
		.replace(/"/g, "&quot;")
		.replace(/</g, "&lt;")
		.replace(/>/g, "&gt;");
}

function isAgencyRoleActive(data) {
	return data === true || data === 1 || data === "1" || data === "True" || data === "true";
}

function isAgencyRoleInactive(data) {
	return data === false || data === 0 || data === "0" || data === "False" || data === "false";
}

const columnsConfig = [
	{
		data: null,
		bSortable: false,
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
			if (isAgencyRoleActive(data))
				return '<span class="label font-weight-bold label-lg label-light-success label-inline">Active</span>';
			if (isAgencyRoleInactive(data))
				return '<span class="label font-weight-bold label-lg label-light-danger label-inline">Inactive</span>';
			return '<span class="text-muted">NA</span>';
		}
	}
];

$(function () {
	if (!globalvar.IsformView) {
		initDataTable();
	}
});

function initDataTable() {
	LoadGridData({
		tableId: "#dt_agencyRoles",
		url: globalvar.listingURL,
		columns: columnsConfig,
		extraParams: [{ name: "searchText", value: $("#txtSearch").val() }],
		loadingHostSelector: "#dvAgencyRoleListing"
	});
}

$("#txtSearch").on("keyup", function () {
	initDataTable();
});
