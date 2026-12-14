"use strict";

/**
 * Renders the dashboard sales column charts from the JSON payload beside each host.
 * ApexCharts is already provided by the global Metronic plugin bundle.
 */
var KTDashboardSalesColumnCharts = function () {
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

        var colors = ["primary", "success", "warning", "info"]
            .map(themeColor)
            .filter(function (color) {
                return !!color;
            });

        var options = {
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
            colors: colors
        };

        try {
            var chart = new ApexCharts(host, options);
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

    return {
        init: function () {
            var hosts = document.querySelectorAll(".sales-column-chart");
            for (var index = 0; index < hosts.length; index++) {
                renderChart(hosts[index]);
            }
        }
    };
}();

jQuery(document).ready(function () {
    KTDashboardSalesColumnCharts.init();
});
