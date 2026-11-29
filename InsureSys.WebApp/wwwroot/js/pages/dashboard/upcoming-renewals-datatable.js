"use strict";

/**
 * Renders the review-list KTDatatable from the JSON payload beside the host.
 * Send reminder posts one row to Dashboard/SendReminder and does not send on its own.
 */
var KTDashboardUpcomingRenewals = function () {
    var initialized = false;
    var monthLabels = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

    var escapeHtml = function (value) {
        return String(value == null ? "" : value)
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#39;");
    };

    var formatRupee = function (value) {
        if (value === null || value === undefined || value === "") {
            return "";
        }

        return "\u20B9 " + Number(value).toLocaleString("en-IN");
    };

    var formatPremiumDate = function (isoDate) {
        var parts = String(isoDate || "").split("-");
        if (parts.length !== 3 || !/^\d{4}$/.test(parts[0]) || !/^\d{2}$/.test(parts[1]) || !/^\d{2}$/.test(parts[2])) {
            return escapeHtml(isoDate);
        }

        var monthIndex = Number(parts[1]) - 1;
        if (monthIndex < 0 || monthIndex > 11) {
            return escapeHtml(isoDate);
        }

        return parts[2] + " " + monthLabels[monthIndex] + " " + parts[0];
    };

    var obligationLabel = function (kind) {
        if (kind === "Due") {
            return '<span class="label label-lg label-light-warning label-inline">Due</span>';
        }

        if (kind === "Renewal") {
            return '<span class="label label-lg label-light-primary label-inline">Renewal</span>';
        }

        if (kind === "Birthday") {
            return '<span class="label label-lg label-light-success label-inline">Birthday</span>';
        }

        if (kind === "Anniversary") {
            return '<span class="label label-lg label-light-info label-inline">Anniversary</span>';
        }

        return escapeHtml(kind);
    };

    var reminderButton = function (row) {
        var customerName = (String(row.firstName || "") + " " + String(row.lastName || "")).trim();
        var occasion = String(row.occasion || row.obligationKind || "");
        var policyNumber = String(row.policyNumber || "");
        var label = occasion === "Due"
            ? "Send reminder to " + customerName + " for policy " + policyNumber
            : "Send " + occasion.toLowerCase() + " reminder to " + customerName;
        var policyAttr = occasion === "Due" && row.policyId != null
            ? ' data-policy-id="' + escapeHtml(row.policyId) + '"'
            : "";

        return '<button type="button" class="btn btn-sm btn-light-primary font-weight-bold js-dashboard-send-reminder"' +
            ' data-encrypted-customer-id="' + escapeHtml(row.encryptedCustomerId) + '"' +
            ' data-occasion="' + escapeHtml(occasion) + '"' +
            policyAttr +
            ' aria-label="' + escapeHtml(label) + '"><i class="flaticon2-bell-2"></i> Send reminder</button>';
    };

    var showToast = function (level, message) {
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
    };

    var sendReminder = function (button) {
        var host = document.getElementById("kt_dashboard_upcoming_renewals");
        var tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');
        var token = tokenInput ? tokenInput.value : "";
        var url = host ? host.getAttribute("data-send-url") : "";
        if (!url || !token) {
            showToast("error", "Unable to send the reminder.");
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
                showToast("info", message);
                return;
            }

            if (response && response.success) {
                showToast("success", message);
                return;
            }

            showToast("warning", message);
        }).fail(function () {
            showToast("error", "Unable to send the reminder.");
        }).always(function () {
            button.disabled = false;
        });
    };

    var readItems = function (host) {
        var payloadElement = document.getElementById(host.id + "-data");
        if (!payloadElement) {
            return null;
        }

        var rawPayload = (payloadElement.textContent || "").trim();
        if (!rawPayload) {
            return null;
        }

        var payload;
        try {
            payload = JSON.parse(rawPayload);
        } catch {
            return null;
        }

        if (!payload || !Array.isArray(payload.items) || payload.items.length === 0) {
            return null;
        }

        return payload.items;
    };

    return {
        init: function () {
            if (initialized) {
                return;
            }

            var host = document.getElementById("kt_dashboard_upcoming_renewals");
            if (!host || typeof jQuery === "undefined" || !jQuery.fn || !jQuery.fn.KTDatatable) {
                return;
            }

            var items = readItems(host);
            if (!items) {
                return;
            }

            var searchInput = document.getElementById(host.id + "_search");
            var obligationSelect = document.getElementById(host.id + "_obligation");
            var datatable = jQuery(host).KTDatatable({
                data: {
                    type: "local",
                    source: items,
                    pageSize: 5
                },
                layout: {
                    scroll: true,
                    footer: false
                },
                rows: {
                    autoHide: false
                },
                sortable: true,
                pagination: true,
                search: {
                    input: searchInput ? jQuery(searchInput) : null,
                    key: "generalSearch"
                },
                columns: [
                    {
                        field: "serialNumber",
                        title: "ID",
                        sortable: false,
                        width: 50,
                        textAlign: "center",
                        autoHide: false,
                        template: function (row) {
                            return escapeHtml(row.serialNumber);
                        }
                    },
                    {
                        field: "policyType",
                        title: "Policy",
                        width: 140,
                        autoHide: false,
                        template: function (row) {
                            return escapeHtml(row.policyType);
                        }
                    },
                    {
                        field: "firstName",
                        title: "Customer",
                        width: 160,
                        autoHide: false,
                        template: function (row) {
                            return escapeHtml((String(row.firstName || "") + " " + String(row.lastName || "")).trim());
                        }
                    },
                    {
                        field: "insurerName",
                        title: "Company",
                        width: 150,
                        autoHide: false,
                        template: function (row) {
                            return escapeHtml(row.insurerName);
                        }
                    },
                    {
                        field: "policyNumber",
                        title: "Policy number",
                        width: 150,
                        autoHide: false,
                        template: function (row) {
                            return '<span class="font-weight-bold">' + escapeHtml(row.policyNumber) + "</span>";
                        }
                    },
                    {
                        field: "premiumDate",
                        title: "Premium date",
                        width: 130,
                        autoHide: false,
                        template: function (row) {
                            return formatPremiumDate(row.premiumDate);
                        }
                    },
                    {
                        field: "lastPremium",
                        title: "Last premium",
                        textAlign: "right",
                        type: "number",
                        width: 130,
                        autoHide: false,
                        template: function (row) {
                            return formatRupee(row.lastPremium);
                        }
                    },
                    {
                        field: "obligationKind",
                        title: "Kind",
                        width: 130,
                        autoHide: false,
                        template: function (row) {
                            return obligationLabel(row.obligationKind);
                        }
                    },
                    {
                        field: "action",
                        title: "Action",
                        sortable: false,
                        width: 180,
                        overflow: "visible",
                        autoHide: false,
                        template: function (row) {
                            return reminderButton(row);
                        }
                    }
                ]
            });

            if (obligationSelect) {
                jQuery(obligationSelect).on("change", function () {
                    datatable.search(jQuery(this).val().toLowerCase(), "obligationKind");
                });
            }

            jQuery(host).on("click", ".js-dashboard-send-reminder", function (event) {
                event.preventDefault();
                sendReminder(this);
            });

            initialized = true;
        }
    };
}();

jQuery(document).ready(function () {
    KTDashboardUpcomingRenewals.init();
});
