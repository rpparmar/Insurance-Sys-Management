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

    var renderChart = function (host) {
        if (typeof ApexCharts === "undefined" || !host || !host.id) {
            return;
        }

        var payloadElement = document.getElementById(host.id + "-data");
        if (!payloadElement) {
            return;
        }

        var rawPayload = (payloadElement.textContent || "").trim();
        if (!rawPayload) {
            return;
        }

        var payload;
        try {
            payload = JSON.parse(rawPayload);
        } catch {
            return;
        }

        if (!payload || !Array.isArray(payload.series)) {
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

        var chart = new ApexCharts(host, options);
        chart.render();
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
