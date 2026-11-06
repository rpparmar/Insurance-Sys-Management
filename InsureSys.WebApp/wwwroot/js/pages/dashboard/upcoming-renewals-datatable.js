"use strict";

/**
 * Renders the upcoming renewals KTDatatable from the JSON payload beside the host.
 * KTDatatable is already provided by the global Metronic script bundle.
 * The reminder button is presentation only and does not call the server.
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

        return escapeHtml(kind);
    };

    var reminderButton = function (row) {
        var customerName = (String(row.firstName || "") + " " + String(row.lastName || "")).trim();
        var policyNumber = String(row.policyNumber || "");
        var label = "Send reminder to " + customerName + " for policy " + policyNumber;

        return '<button type="button" class="btn btn-sm btn-light-primary font-weight-bold js-dashboard-send-reminder" aria-label="' +
            escapeHtml(label) + '"><i class="flaticon2-bell-2"></i> Send reminder</button>';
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
                        title: "Due / renewal",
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
            });

            initialized = true;
        }
    };
}();

jQuery(document).ready(function () {
    KTDashboardUpcomingRenewals.init();
});
