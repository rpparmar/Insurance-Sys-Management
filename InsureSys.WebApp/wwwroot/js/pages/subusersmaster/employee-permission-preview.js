(function ($) {
    "use strict";

    var matchingCodes = new Set();
    var searchActive = false;
    var statusFilter = "all";
    var searchTimer = null;

    function previewItems() {
        return $(".js-permission-preview-item");
    }

    function itemMatchesStatus($item) {
        var status = String($item.attr("data-preview-status") || "");
        if (statusFilter === "granted")
            return status === "granted";
        if (statusFilter === "not-granted")
            return status === "not-granted";
        if (statusFilter === "unavailable")
            return status === "unavailable";
        var overrideState = String($item.attr("data-override-state") || "Inherit");
        if (statusFilter === "inherited")
            return overrideState === "Inherit";
        if (statusFilter === "allow")
            return overrideState === "Allow";
        if (statusFilter === "deny")
            return overrideState === "Deny";
        return true;
    }

    function matchesSearch($item, query) {
        if (!query)
            return true;

        var code = String($item.attr("data-permission-code") || "").toLowerCase();
        var name = String($item.attr("data-permission-name") || "").toLowerCase();
        var description = String($item.attr("data-permission-description") || "").toLowerCase();
        var moduleName = String($item.attr("data-module-name") || "").toLowerCase();
        return code.indexOf(query) >= 0
            || name.indexOf(query) >= 0
            || description.indexOf(query) >= 0
            || moduleName.indexOf(query) >= 0;
    }

    function applyFilters() {
        var query = String($("#txtPermissionSearch").val() || "").trim().toLowerCase();
        searchActive = query.length > 0 || statusFilter !== "all";
        matchingCodes = new Set();

        previewItems().each(function () {
            var $item = $(this);
            var code = $item.attr("data-permission-code");
            var matches = matchesSearch($item, query) && itemMatchesStatus($item);
            $item.toggleClass("permission-search-match", searchActive && matches);
            $item.closest("td, .js-permission-advanced-item").toggleClass("d-none", searchActive && !matches);
            if (matches && code)
                matchingCodes.add(code);
        });

        $(".permission-module-row").each(function () {
            var $row = $(this);
            var moduleKey = $row.attr("data-module-key");
            var moduleName = String($row.attr("data-module-name") || "").toLowerCase();
            var moduleHasMatch = false;
            previewItems().each(function () {
                if ($(this).attr("data-module-key") === moduleKey && matchingCodes.has($(this).attr("data-permission-code")))
                    moduleHasMatch = true;
            });

            var moduleNameMatch = query.length > 0 && moduleName.indexOf(query) >= 0 && statusFilter === "all";
            var visible = !searchActive || moduleHasMatch || moduleNameMatch;
            $row.toggleClass("d-none", !visible);

            var $advanced = $("#advanced-" + moduleKey);
            var $button = $('.js-permission-advanced[data-module-key="' + moduleKey + '"]');
            if (visible && searchActive && moduleHasMatch)
                setAdvancedExpanded($button, true);

            if ($advanced.length)
                $advanced.toggleClass("d-none", !visible || $button.attr("aria-expanded") !== "true");
        });

        $(".permission-group-row").each(function () {
            var groupKey = $(this).attr("data-group-key");
            var visible = false;
            $(".permission-module-row").each(function () {
                if ($(this).hasClass("d-none"))
                    return;
                var $group = $(this).prevAll(".permission-group-row").first();
                if ($group.attr("data-group-key") === groupKey)
                    visible = true;
            });
            $(this).toggleClass("d-none", searchActive && !visible);
        });

        var total = previewItems().length;
        if (searchActive) {
            $("#permissionSearchCount")
                .removeClass("d-none")
                .text(matchingCodes.size + " of " + total + " permissions shown");
        } else {
            $("#permissionSearchCount").addClass("d-none").text("");
        }

        $("#permissionSearchEmpty").toggleClass("d-none", !searchActive || matchingCodes.size > 0);
    }

    function matrixDisplay() {
        return window.PermissionMatrixDisplay || null;
    }

    function setAdvancedExpanded($button, isExpanded) {
        var display = matrixDisplay();
        if (display)
            display.setAdvancedExpanded($button, isExpanded);
    }

    function setAllAdvanced(isExpanded) {
        var display = matrixDisplay();
        if (!display)
            return;

        display.setAllAdvanced(isExpanded, function (moduleKey) {
            return !searchActive || !$('.permission-module-row[data-module-key="' + moduleKey + '"]').hasClass("d-none");
        });
    }

    function resetFilters() {
        $("#txtPermissionSearch").val("");
        $("#drpPermissionStatusFilter").val("all");
        statusFilter = "all";
        $(".js-permission-preview-item").closest("td, .js-permission-advanced-item").removeClass("d-none");
        applyFilters();
    }

    $(function () {
        if (typeof $('[data-toggle="tooltip"]').tooltip === "function")
            $('[data-toggle="tooltip"]').tooltip();

        $("#txtPermissionSearch").on("keyup", function () {
            if (searchTimer)
                window.clearTimeout(searchTimer);
            searchTimer = window.setTimeout(applyFilters, 150);
        });

        $("#drpPermissionStatusFilter").on("change", function () {
            statusFilter = String($(this).val() || "all");
            applyFilters();
        });

        $("#btnClearPermissionSearch").on("click", function () {
            $("#txtPermissionSearch").val("");
            applyFilters();
        });

        $("#btnResetPermissionFilters").on("click", resetFilters);

        $("#btnExpandAllPermissions").on("click", function () {
            setAllAdvanced(true);
        });

        $("#btnCollapseAllPermissions").on("click", function () {
            setAllAdvanced(false);
        });

        $(".js-permission-advanced").on("click", function () {
            var $button = $(this);
            var expanded = $button.attr("aria-expanded") === "true";
            setAdvancedExpanded($button, !expanded);
        });
    });
})(jQuery);
