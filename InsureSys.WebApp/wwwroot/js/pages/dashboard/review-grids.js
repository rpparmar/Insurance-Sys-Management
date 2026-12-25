"use strict";

/**
 * Loads the dashboard review grids through LoadGridData.
 * Send reminder posts one row and reloads only the grid that owned the button.
 */
function formatReviewDate(data) {
    if (!data || data === "NA" || !moment(data).isValid()) {
        return "NA";
    }

    return moment(data).format("YYYY/MM/DD");
}

function formatFollowUpDate(data) {
    if (!data || data === "NA" || !moment(data).isValid()) {
        return "NA";
    }

    var followUp = moment(data);
    if (followUp.hours() === 0 && followUp.minutes() === 0 && followUp.seconds() === 0) {
        return followUp.format("YYYY/MM/DD");
    }

    return followUp.format("YYYY/MM/DD HH:mm");
}

function reviewLeadText(data) {
    if (data === null || data === undefined || data === "" || data === "NA") {
        return "NA";
    }

    return escapeReviewHtml(data);
}

function reviewLeadNotes(data) {
    if (data === null || data === undefined || data === "" || data === "NA") {
        return "NA";
    }

    var notes = String(data);
    var shortened = notes.length > 60 ? notes.substring(0, 60) : notes;
    return '<span title="' + escapeReviewHtml(notes) + '">' + escapeReviewHtml(shortened) + "</span>";
}

function leadFollowUpReminderButton() {
    // Encrypted lead token is attached here when reminder sending is wired.
    return '<button type="button" class="btn btn-sm btn-light-primary js-lead-followup-reminder"' +
        ' title="Reminder sending for leads is not available yet.">' +
        '<i class="flaticon2-bell-2"></i> Send Reminder</button>';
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

var occasionColumns = [
    { data: "FirstName", bSortable: true },
    { data: "LastName", bSortable: true },
    { data: "Phone", bSortable: true },
    { data: "Email", bSortable: true },
    { data: "Occasion", bSortable: true },
    {
        data: "OccasionDate",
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
            var occasion = row && row.Occasion ? row.Occasion : "";
            if (occasion !== "Birthday" && occasion !== "Anniversary") {
                return "";
            }

            return reviewReminderButton(row, occasion, "occasion");
        }
    }
];

var leadFollowUpColumns = [
    {
        data: "FirstName",
        bSortable: true,
        render: function (data) {
            return reviewLeadText(data);
        }
    },
    {
        data: "LastName",
        bSortable: true,
        render: function (data) {
            return reviewLeadText(data);
        }
    },
    {
        data: "PhoneNumber",
        bSortable: true,
        render: function (data) {
            return reviewLeadText(data);
        }
    },
    {
        data: "Email",
        bSortable: true,
        render: function (data) {
            return reviewLeadText(data);
        }
    },
    {
        data: "PolicyType",
        bSortable: true,
        render: function (data) {
            return reviewLeadText(data);
        }
    },
    {
        data: "LeadSource",
        bSortable: false,
        render: function (data) {
            return reviewLeadText(data);
        }
    },
    {
        data: "LeadStatus",
        bSortable: true,
        render: function (data) {
            return reviewLeadText(data);
        }
    },
    {
        data: "InquiryDate",
        bSortable: true,
        render: function (data) {
            return formatReviewDate(data);
        }
    },
    {
        data: "NextFollowUpDate",
        bSortable: true,
        render: function (data) {
            return formatFollowUpDate(data);
        }
    },
    {
        data: "Notes",
        bSortable: false,
        render: function (data) {
            return reviewLeadNotes(data);
        }
    },
    {
        title: "Actions",
        bSortable: false,
        defaultContent: "",
        className: "text-center",
        render: function () {
            return leadFollowUpReminderButton();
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

function initLeadFollowUpGrid() {
    LoadGridData({
        tableId: "#dt_dashboard_lead_followups",
        url: dashboardGrids.leadFollowUpUrl,
        columns: leadFollowUpColumns,
        extraParams: [{ name: "searchText", value: $("#txtLeadFollowUpSearch").val() }],
        scrollY: "50vh",
        scrollX: true,
        loadingHostSelector: "#dvLeadFollowUpListing"
    });
}

function initOccasionGrid() {
    LoadGridData({
        tableId: "#dt_dashboard_occasions",
        url: dashboardGrids.occasionUrl,
        columns: occasionColumns,
        extraParams: [
            { name: "searchText", value: $("#txtOccasionSearch").val() },
            { name: "occasionFilter", value: $("#ddlOccasionFilter").val() }
        ],
        scrollY: "50vh",
        scrollX: true,
        loadingHostSelector: "#dvOccasionListing"
    });
}

var reviewGridLoaders = {
    policy: initPolicyGrid,
    occasion: initOccasionGrid,
    leadFollowUp: initLeadFollowUpGrid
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
    initOccasionGrid();
    initLeadFollowUpGrid();
});

$("#txtPolicySearch").on("keyup", function () {
    initPolicyGrid();
});

$("#txtOccasionSearch").on("keyup", function () {
    initOccasionGrid();
});

$("#txtLeadFollowUpSearch").on("keyup", function () {
    initLeadFollowUpGrid();
});

$("#ddlOccasionFilter").on("change", function () {
    initOccasionGrid();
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
