"use strict";

/**
 * Renders the dashboard sales column charts from the JSON payload beside each host.
 * ApexCharts is already provided by the global Metronic plugin bundle.
 * A period change updates the existing instances and ignores a stale response.
 */
var KTDashboardSalesColumnCharts = function () {
    var chartInstances = {};
    var periodRequestId = 0;
    var selectedPeriod = "";

    var themeColor = function (token) {
        if (typeof KTApp === "undefined" || !KTApp.getSettings) {
            return undefined;
        }

        var settings = KTApp.getSettings();
        if (!settings || !settings.colors || !settings.colors.theme || !settings.colors.theme.base) {
            return undefined;
        }

        return settings.colors.theme.base[token];
    };

    var fontFamily = function () {
        if (typeof KTApp === "undefined" || !KTApp.getSettings) {
            return "Poppins";
        }

        var settings = KTApp.getSettings();
        return settings && settings["font-family"] ? settings["font-family"] : "Poppins";
    };

    var formatRupee = function (value) {
        return "\u20B9 " + Number(value).toLocaleString("en-IN");
    };

    var listingHostFor = function (chartElement) {
        if (!chartElement || !chartElement.id) {
            return null;
        }

        return document.getElementById(chartElement.id + "-host");
    };

    var setChartSpinner = function (listingHost, isLoading) {
        if (!listingHost) {
            return;
        }

        listingHost.classList.toggle("is-loading", !!isLoading);
        var overlay = listingHost.querySelector(".dt-listing-overlay");
        if (!overlay) {
            return;
        }

        overlay.setAttribute("aria-busy", isLoading ? "true" : "false");
        overlay.setAttribute("aria-hidden", isLoading ? "false" : "true");
    };

    var emptyMessage = function () {
        var dropdown = document.getElementById("ddlSalesPeriod");
        return dropdown ? (dropdown.dataset.noSales || "") : "";
    };

    var loadFailedMessage = function () {
        var dropdown = document.getElementById("ddlSalesPeriod");
        return dropdown ? (dropdown.dataset.loadFailed || "") : "";
    };

    var chartHosts = function () {
        return document.querySelectorAll(".sales-column-chart");
    };

    var setAllChartSpinners = function (isLoading) {
        var hosts = chartHosts();
        for (var index = 0; index < hosts.length; index++) {
            setChartSpinner(listingHostFor(hosts[index]), isLoading);
        }
    };

    var buildOptions = function (payload) {
        var colors = ["primary", "success", "warning", "info"]
            .map(themeColor)
            .filter(function (color) {
                return !!color;
            });

        return {
            series: payload.series,
            chart: {
                type: "bar",
                height: 350,
                toolbar: { show: false },
                fontFamily: fontFamily()
            },
            plotOptions: {
                bar: {
                    horizontal: false,
                    columnWidth: "55%",
                    endingShape: "rounded"
                }
            },
            dataLabels: { enabled: false },
            stroke: {
                show: true,
                width: 2,
                colors: ["transparent"]
            },
            xaxis: {
                categories: payload.categories || []
            },
            yaxis: {
                title: { text: payload.valueAxisTitle || "" },
                labels: {
                    formatter: formatRupee
                }
            },
            fill: { opacity: 1 },
            legend: { position: "bottom" },
            tooltip: {
                y: {
                    formatter: formatRupee
                }
            },
            colors: colors,
            noData: {
                text: emptyMessage(),
                align: "center",
                verticalAlign: "middle"
            }
        };
    };

    var updatePeriodText = function (elementId, periodLabel) {
        var label = document.getElementById(elementId + "-period");
        if (label) {
            label.textContent = periodLabel || "";
        }
    };

    var updateChart = function (payload) {
        if (!payload || !payload.elementId) {
            return;
        }

        var chart = chartInstances[payload.elementId];
        updatePeriodText(payload.elementId, payload.periodLabel);
        if (!chart) {
            return;
        }

        chart.updateOptions({
            series: payload.series || [],
            xaxis: { categories: payload.categories || [] },
            yaxis: {
                title: { text: payload.valueAxisTitle || "" },
                labels: { formatter: formatRupee }
            },
            noData: {
                text: emptyMessage(),
                align: "center",
                verticalAlign: "middle"
            }
        });
    };

    var renderChart = function (host) {
        var listingHost = listingHostFor(host);
        var finish = function () {
            setChartSpinner(listingHost, false);
        };

        if (typeof ApexCharts === "undefined" || !host || !host.id) {
            finish();
            return;
        }

        setChartSpinner(listingHost, true);

        var payloadElement = document.getElementById(host.id + "-data");
        if (!payloadElement) {
            finish();
            return;
        }

        var rawPayload = (payloadElement.textContent || "").trim();
        if (!rawPayload) {
            finish();
            return;
        }

        var payload;
        try {
            payload = JSON.parse(rawPayload);
        } catch (error) {
            finish();
            return;
        }

        if (!payload || !Array.isArray(payload.series)) {
            finish();
            return;
        }

        try {
            var chart = new ApexCharts(host, buildOptions(payload));
            chartInstances[host.id] = chart;
            var rendered = chart.render();
            if (rendered && typeof rendered.then === "function") {
                rendered.then(finish, finish);
            } else {
                finish();
            }
        } catch (error) {
            finish();
        }
    };

    var restorePeriod = function (dropdown) {
        if (dropdown && selectedPeriod) {
            dropdown.value = selectedPeriod;
        }
    };

    var showLoadError = function () {
        if (typeof toastr !== "undefined") {
            toastr.error(loadFailedMessage());
        }
    };

    var changePeriod = function (dropdown) {
        var url = window.dashboardGrids ? dashboardGrids.salesChartsUrl : "";
        var nextPeriod = dropdown ? dropdown.value : "";
        if (!url) {
            restorePeriod(dropdown);
            showLoadError();
            return;
        }

        var requestId = ++periodRequestId;
        setAllChartSpinners(true);

        jQuery.ajax({
            url: url,
            type: "GET",
            data: { period: nextPeriod },
            dataType: "json"
        }).done(function (charts) {
            if (requestId !== periodRequestId) {
                return;
            }

            if (!Array.isArray(charts)) {
                restorePeriod(dropdown);
                showLoadError();
                return;
            }

            for (var index = 0; index < charts.length; index++) {
                updateChart(charts[index]);
            }

            selectedPeriod = nextPeriod;
        }).fail(function () {
            if (requestId !== periodRequestId) {
                return;
            }

            restorePeriod(dropdown);
            showLoadError();
        }).always(function () {
            if (requestId !== periodRequestId) {
                return;
            }

            setAllChartSpinners(false);
        });
    };

    return {
        init: function () {
            var dropdown = document.getElementById("ddlSalesPeriod");
            selectedPeriod = dropdown ? dropdown.value : "";

            var hosts = chartHosts();
            for (var index = 0; index < hosts.length; index++) {
                renderChart(hosts[index]);
            }

            if (dropdown) {
                jQuery(dropdown).on("change", function () {
                    changePeriod(dropdown);
                });
            }
        }
    };
}();

jQuery(document).ready(function () {
    KTDashboardSalesColumnCharts.init();
});
