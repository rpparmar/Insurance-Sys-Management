"use strict";

/**
 * Loads the three dashboard review grids through LoadGridData.
 * Send reminder posts one row and reloads only the grid that owned the button.
 */
function formatReviewDate(data) {
    if (!data || data === "NA" || !moment(data).isValid()) {
        return "NA";
    }

    return moment(data).format("YYYY/MM/DD");
}

function formatReviewPremium(data) {
    if (data === null || data === undefined || data === "" || data === "NA") {
        return "NA";
    }

    var amount = Number(data);
    if (!isFinite(amount)) {
        return "NA";
    }

    return "\u20B9 " + amount.toLocaleString("en-IN");
}

function escapeReviewHtml(value) {
    return String(value == null ? "" : value)
        .replace(/&/g, "&amp;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;")
        .replace(/"/g, "&quot;")
        .replace(/'/g, "&#39;");
}

function hasReviewToken(value) {
    return value !== null && value !== undefined && value !== "" && value !== "NA";
}

function reviewReminderButton(row, occasion, gridKey) {
    var token = row.EncryptedCustomerId;
    if (!hasReviewToken(token)) {
        return "";
    }

    var policyAttr = "";
    if (occasion === "Due") {
        var policyId = parseInt(row.PolicyId, 10);
        if (!policyId || policyId <= 0) {
            return "";
        }

        policyAttr = ' data-policy-id="' + escapeReviewHtml(policyId) + '"';
    }

    return '<button type="button" class="btn btn-sm btn-light-primary js-dashboard-send-reminder"' +
        ' data-encrypted-customer-id="' + escapeReviewHtml(token) + '"' +
        ' data-occasion="' + escapeReviewHtml(occasion) + '"' +
        ' data-grid="' + escapeReviewHtml(gridKey) + '"' +
        policyAttr +
        '><i class="flaticon2-bell-2"></i> Send reminder</button>';
}

var policyColumns = [
    { data: "FirstName", bSortable: true },
    { data: "LastName", bSortable: true },
    { data: "PolicyType", bSortable: true },
    { data: "InsurerName", bSortable: true },
    { data: "PolicyNumber", bSortable: true },
    {
        data: "PremiumDate",
        bSortable: true,
        render: function (data) {
            return formatReviewDate(data);
        }
    },
    {
        data: "Premium",
        bSortable: true,
        className: "text-right",
        render: function (data) {
            return formatReviewPremium(data);
        }
    },
    {
        title: "Actions",
        bSortable: false,
        defaultContent: "",
        className: "text-center",
        render: function (data, type, row) {
            return reviewReminderButton(row, "Due", "policy");
        }
    }
];

var anniversaryColumns = [
    { data: "FirstName", bSortable: true },
    { data: "LastName", bSortable: true },
    { data: "Phone", bSortable: true },
    { data: "Email", bSortable: true },
    {
        data: "Anniversary",
        bSortable: true,
        render: function (data) {
            return formatReviewDate(data);
        }
    },
    {
        title: "Actions",
        bSortable: false,
        defaultContent: "",
        className: "text-center",
        render: function (data, type, row) {
            return reviewReminderButton(row, "Anniversary", "anniversary");
        }
    }
];

var birthdayColumns = [
    { data: "FirstName", bSortable: true },
    { data: "LastName", bSortable: true },
    { data: "Phone", bSortable: true },
    { data: "Email", bSortable: true },
    {
        data: "Birthday",
        bSortable: true,
        render: function (data) {
            return formatReviewDate(data);
        }
    },
    {
        title: "Actions",
        bSortable: false,
        defaultContent: "",
        className: "text-center",
        render: function (data, type, row) {
            return reviewReminderButton(row, "Birthday", "birthday");
        }
    }
];

function initPolicyGrid() {
    LoadGridData({
        tableId: "#dt_dashboard_policies",
        url: dashboardGrids.policyUrl,
        columns: policyColumns,
        extraParams: [{ name: "searchText", value: $("#txtPolicySearch").val() }],
        scrollY: "50vh",
        scrollX: true,
        loadingHostSelector: "#dvPolicyListing"
    });
}

function initAnniversaryGrid() {
    LoadGridData({
        tableId: "#dt_dashboard_anniversaries",
        url: dashboardGrids.anniversaryUrl,
        columns: anniversaryColumns,
        extraParams: [{ name: "searchText", value: $("#txtAnniversarySearch").val() }],
        scrollY: "50vh",
        scrollX: true,
        loadingHostSelector: "#dvAnniversaryListing"
    });
}

function initBirthdayGrid() {
    LoadGridData({
        tableId: "#dt_dashboard_birthdays",
        url: dashboardGrids.birthdayUrl,
        columns: birthdayColumns,
        extraParams: [{ name: "searchText", value: $("#txtBirthdaySearch").val() }],
        scrollY: "50vh",
        scrollX: true,
        loadingHostSelector: "#dvBirthdayListing"
    });
}

var reviewGridLoaders = {
    policy: initPolicyGrid,
    anniversary: initAnniversaryGrid,
    birthday: initBirthdayGrid
};

function showReviewToast(level, message) {
    if (typeof toastr === "undefined") {
        return;
    }

    if (level === "success") {
        toastr.success(message);
        return;
    }

    if (level === "info") {
        toastr.info(message);
        return;
    }

    if (level === "error") {
        toastr.error(message);
        return;
    }

    toastr.warning(message);
}

$(function () {
    if (!window.dashboardGrids) {
        return;
    }

    initPolicyGrid();
    initAnniversaryGrid();
    initBirthdayGrid();
});

$("#txtPolicySearch").on("keyup", function () {
    initPolicyGrid();
});

$("#txtAnniversarySearch").on("keyup", function () {
    initAnniversaryGrid();
});

$("#txtBirthdaySearch").on("keyup", function () {
    initBirthdayGrid();
});

$(document).on("click", ".js-dashboard-send-reminder", function (event) {
    event.preventDefault();
    var button = this;
    var tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');
    var token = tokenInput ? tokenInput.value : "";
    var url = window.dashboardGrids ? dashboardGrids.sendUrl : "";
    if (!url || !token) {
        showReviewToast("error", "Unable to send the reminder.");
        return;
    }

    var occasion = button.getAttribute("data-occasion") || "";
    var payload = {
        __RequestVerificationToken: token,
        encryptedCustomerId: button.getAttribute("data-encrypted-customer-id") || "",
        occasion: occasion
    };
    if (occasion === "Due") {
        payload.policyId = button.getAttribute("data-policy-id") || "";
    }

    button.disabled = true;
    jQuery.ajax({
        url: url,
        type: "POST",
        data: payload,
        headers: { RequestVerificationToken: token }
    }).done(function (response) {
        var message = response && response.message ? response.message : "Unable to send the reminder.";
        if (response && response.alreadySent) {
            showReviewToast("info", message);
            return;
        }

        if (response && response.success) {
            showReviewToast("success", message);
            var loader = reviewGridLoaders[button.getAttribute("data-grid")];
            if (loader) {
                loader();
            }
            return;
        }

        showReviewToast("warning", message);
    }).fail(function () {
        showReviewToast("error", "Unable to send the reminder.");
    }).always(function () {
        button.disabled = false;
    });
});
