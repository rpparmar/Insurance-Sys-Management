(function ($) {
    "use strict";

    var requiredPermissions = new Map();
    var permissionMeta = new Map();
    var baseline = new Map();
    var current = new Map();
    var originalCodes = [];
    var dirty = false;
    var saving = false;
    var pendingResetAll = false;
    var reloadRequired = false;

    function encodeText(value) {
        return String(value == null ? "" : value)
            .replace(/&/g, "&amp;")
            .replace(/"/g, "&quot;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;");
    }

    function loadMetadata() {
        var raw = $("#employeeOverrideDependencyData").text();
        if (!raw)
            return;
        try {
            var parsed = JSON.parse(raw);
            var required = parsed.requiredPermissions || {};
            Object.keys(required).forEach(function (code) {
                requiredPermissions.set(code, (required[code] || []).slice());
            });
            var permissions = parsed.permissions || {};
            Object.keys(permissions).forEach(function (code) {
                permissionMeta.set(code, permissions[code] || {});
            });
        } catch (ex) {
            requiredPermissions = new Map();
        }
    }

    function readRows() {
        $(".js-override-row").each(function () {
            var $row = $(this);
            var code = String($row.attr("data-permission-code") || "");
            var state = String($row.find(".js-override-state").val() || "Inherit");
            baseline.set(code, state);
            current.set(code, state);
        });
        originalCodes = String($("#overrideOriginalCodes").val() || "")
            .split(",")
            .map(function (item) { return item.trim(); })
            .filter(function (item) { return item.length > 0; });
    }

    function transitivePrerequisites(code, seen) {
        seen = seen || new Set();
        var result = [];
        (requiredPermissions.get(code) || []).forEach(function (required) {
            if (seen.has(required))
                return;
            seen.add(required);
            result.push(required);
            transitivePrerequisites(required, seen).forEach(function (item) {
                if (result.indexOf(item) < 0)
                    result.push(item);
            });
        });
        return result;
    }

    function isProvisionallyGranted(code) {
        var state = current.get(code) || "Inherit";
        if (state === "Deny")
            return false;
        if (state === "Allow")
            return true;
        var $row = $('.js-override-row[data-permission-code="' + code + '"]');
        return String($row.attr("data-role-granted") || "") === "true";
    }

    function missingPrerequisites(code) {
        return transitivePrerequisites(code).filter(function (required) {
            return !isProvisionallyGranted(required);
        });
    }

    function recalculate() {
        var inherited = 0;
        var allowed = 0;
        var denied = 0;
        var effective = 0;

        $(".js-override-row").each(function () {
            var $row = $(this);
            var code = String($row.attr("data-permission-code") || "");
            var state = current.get(code) || "Inherit";
            var granted = isProvisionallyGranted(code);
            var missing = granted ? missingPrerequisites(code) : [];
            var isEffective = granted && missing.length === 0 && $("#overrideCanEdit").val() === "true";
            var unavailable = granted && missing.length > 0;

            if (state === "Inherit")
                inherited += 1;
            else if (state === "Allow")
                allowed += 1;
            else if (state === "Deny")
                denied += 1;
            if (isEffective)
                effective += 1;

            $row.attr("data-override-state", state);
            $row.attr("data-effective", isEffective ? "true" : "false");
            $row.attr("data-unavailable", unavailable ? "true" : "false");
            $row.find(".js-effective-access").text(isEffective ? "Granted" : (unavailable ? "Unavailable" : "Not Granted"));
            $row.find(".js-override-state").toggleClass("text-success", state === "Allow")
                .toggleClass("text-danger", state === "Deny");

            var reason = $row.find(".js-override-reason");
            if (state === "Deny")
                reason.text("Explicit Deny");
            else if (unavailable)
                reason.text("Unavailable because required permissions are missing.");
            else if (isEffective && state === "Allow")
                reason.text("Explicit Allow");
            else if (isEffective)
                reason.text("Inherited from Role");
            else
                reason.text("Not granted by Role");
        });

        $("#countInherited").text(inherited);
        $("#countAllow").text(allowed);
        $("#countDeny").text(denied);
        $("#countEffective").text(effective);
        updateModuleCounts();
        updateDirty();
        applyFilters();
    }

    function updateModuleCounts() {
        $(".js-override-module").each(function () {
            var moduleKey = $(this).attr("data-module-key");
            var inherited = 0;
            var allowed = 0;
            var denied = 0;
            $('.js-override-row[data-module-key="' + moduleKey + '"]').each(function () {
                var state = current.get(String($(this).attr("data-permission-code") || "")) || "Inherit";
                if (state === "Allow")
                    allowed += 1;
                else if (state === "Deny")
                    denied += 1;
                else
                    inherited += 1;
            });
            $('.js-module-counts[data-module-key="' + moduleKey + '"]').text(
                "Inherited " + inherited + " · Allow " + allowed + " · Deny " + denied
            );
        });
    }

    function updateDirty() {
        dirty = pendingResetAll;
        current.forEach(function (state, code) {
            if ((baseline.get(code) || "Inherit") !== state)
                dirty = true;
        });
        $("#btnSaveOverrides").prop("disabled", reloadRequired || saving || !dirty || $("#overrideCanEdit").val() !== "true" && !pendingResetAll);
    }

    function applyFilters() {
        var query = String($("#txtOverrideSearch").val() || "").trim().toLowerCase();
        var filter = String($("#drpOverrideFilter").val() || "all");
        $(".js-override-row").each(function () {
            var $row = $(this);
            var haystack = [
                $row.attr("data-permission-code"),
                $row.attr("data-permission-name"),
                $row.attr("data-permission-description"),
                $row.attr("data-module-name")
            ].join(" ").toLowerCase();
            var state = current.get(String($row.attr("data-permission-code") || "")) || "Inherit";
            var matchesQuery = !query || haystack.indexOf(query) >= 0;
            var matchesFilter = filter === "all"
                || (filter === "inherited" && state === "Inherit")
                || (filter === "overridden" && state !== "Inherit")
                || (filter === "allow" && state === "Allow")
                || (filter === "deny" && state === "Deny")
                || (filter === "effective" && $row.attr("data-effective") === "true")
                || (filter === "unavailable" && $row.attr("data-unavailable") === "true");
            $row.toggleClass("d-none", !(matchesQuery && matchesFilter));
        });
    }

    function snapshotStates() {
        var copy = new Map();
        current.forEach(function (state, code) { copy.set(code, state); });
        return copy;
    }

    function restoreStates(snapshot) {
        snapshot.forEach(function (state, code) {
            current.set(code, state);
            $('.js-override-row[data-permission-code="' + code + '"] .js-override-state').val(state);
        });
        pendingResetAll = false;
        recalculate();
    }

    function applyState(code, state) {
        current.set(code, state);
        $('.js-override-row[data-permission-code="' + code + '"] .js-override-state').val(state);
    }

    function confirmAllow(code, nextState) {
        if (nextState !== "Allow") {
            applyState(code, nextState);
            recalculate();
            return;
        }

        var missing = missingPrerequisites(code).filter(function (required) {
            return (current.get(required) || "Inherit") !== "Allow";
        });
        if (missing.length === 0) {
            applyState(code, "Allow");
            recalculate();
            return;
        }

        var previous = snapshotStates();
        var names = missing.map(function (item) {
            var meta = permissionMeta.get(item) || {};
            return encodeText(meta.displayName || item);
        }).join(", ");
        Swal.fire({
            title: "Allow required permissions?",
            html: "Allowing this permission also needs: <strong>" + names + "</strong>. Existing Deny values will be changed only if you confirm.",
            icon: "warning",
            showCancelButton: true,
            confirmButtonText: "Yes, Allow required permissions",
            cancelButtonText: "Cancel"
        }).then(function (result) {
            if (!result.value) {
                restoreStates(previous);
                return;
            }
            missing.forEach(function (required) {
                if (!isProvisionallyGranted(required) || (current.get(required) || "Inherit") === "Deny")
                    applyState(required, "Allow");
            });
            applyState(code, "Allow");
            recalculate();
        });
    }

    function buildPayload(confirmResetAll) {
        var overrides = [];
        var restored = [];
        current.forEach(function (state, code) {
            if (state === "Allow" || state === "Deny")
                overrides.push({ permissionCode: code, state: state });
            if ((baseline.get(code) || "Inherit") !== "Inherit" && state === "Inherit")
                restored.push(code);
        });
        originalCodes.forEach(function (code) {
            if ((current.get(code) || "Inherit") === "Inherit" && restored.indexOf(code) < 0)
                restored.push(code);
        });
        return {
            employeeUserId: Number($("#overrideEmployeeUserId").val() || 0),
            roleId: Number($("#overrideRoleId").val() || 0),
            assignmentRowVersion: $("#overrideAssignmentRowVersion").val(),
            roleRowVersion: $("#overrideRoleRowVersion").val(),
            overrideRevision: $("#overrideRevision").val() === "" ? null : Number($("#overrideRevision").val()),
            catalogueVersion: $("#overrideCatalogueVersion").val(),
            overrides: overrides,
            expectedOverrideCodes: originalCodes,
            restoredToInherit: restored,
            confirmResetAll: !!confirmResetAll
        };
    }

    function requireReload(message) {
        reloadRequired = true;
        toastr.error(message || "This employee's permission configuration has been changed by another user. Reload the page and try again.");
        updateDirty();
    }

    function hasCompleteSuccessState(response) {
        return !!(response
            && response.assignmentRowVersion
            && response.roleRowVersion
            && typeof response.overrideRevision === "number"
            && Array.isArray(response.originalOverrideCodes)
            && Array.isArray(response.permissions));
    }

    function synchronize(response) {
        $("#overrideAssignmentRowVersion").val(response.assignmentRowVersion);
        $("#overrideRoleRowVersion").val(response.roleRowVersion);
        $("#overrideRevision").val(response.overrideRevision);
        $("#overrideOriginalCodes").val(response.originalOverrideCodes.join(","));
        response.permissions.forEach(function (item) {
            applyState(item.permissionCode, item.overrideState || "Inherit");
            var $row = $('.js-override-row[data-permission-code="' + item.permissionCode + '"]');
            $row.attr("data-role-granted", item.isGrantedByRole ? "true" : "false");
        });
        pendingResetAll = false;
        readRows();
        recalculate();
    }

    function postOverrides(url, payload) {
        if (saving || reloadRequired)
            return;
        saving = true;
        updateDirty();
        var token = $('input[name="__RequestVerificationToken"]').val();
        $.ajax({
            type: "POST",
            url: url,
            contentType: "application/json; charset=utf-8",
            data: JSON.stringify(payload),
            headers: { RequestVerificationToken: token },
            success: function (response) {
                saving = false;
                if (response && response.success) {
                    if (!hasCompleteSuccessState(response)) {
                        requireReload("The overrides were saved, but the page could not refresh the latest tokens. Reload the page before saving again.");
                        return;
                    }
                    toastr.success(response.message || "Saved.");
                    synchronize(response);
                    return;
                }
                toastr.error(response && response.message ? response.message : "Unable to save employee permission overrides.");
                updateDirty();
            },
            error: function (xhr) {
                saving = false;
                var message = xhr.responseJSON && xhr.responseJSON.message
                    ? xhr.responseJSON.message
                    : "Unable to save employee permission overrides.";
                if (xhr.status === 409) {
                    requireReload(message);
                    return;
                }
                toastr.error(message);
                updateDirty();
            }
        });
    }

    $(function () {
        loadMetadata();
        readRows();
        recalculate();

        $(".js-override-state").on("change", function () {
            if (saving || reloadRequired)
                return;
            var $row = $(this).closest(".js-override-row");
            confirmAllow(String($row.attr("data-permission-code") || ""), String($(this).val() || "Inherit"));
        });

        $("#txtOverrideSearch").on("keyup", applyFilters);
        $("#drpOverrideFilter").on("change", applyFilters);

        $("#btnExpandOverrideModules").on("click", function () {
            $(".js-override-module-body").removeClass("d-none");
            $(".js-toggle-override-module").attr("aria-expanded", "true");
        });
        $("#btnCollapseOverrideModules").on("click", function () {
            $(".js-override-module-body").addClass("d-none");
            $(".js-toggle-override-module").attr("aria-expanded", "false");
        });
        $(".js-toggle-override-module").on("click", function () {
            var moduleKey = $(this).attr("data-module-key");
            var $body = $('.js-override-module-body[data-module-key="' + moduleKey + '"]');
            var expanded = $(this).attr("aria-expanded") === "true";
            $body.toggleClass("d-none", expanded);
            $(this).attr("aria-expanded", expanded ? "false" : "true");
        });

        $(".js-reset-module").on("click", function () {
            var moduleKey = $(this).attr("data-module-key");
            var affected = 0;
            $('.js-override-row[data-module-key="' + moduleKey + '"]').each(function () {
                if ((current.get(String($(this).attr("data-permission-code") || "")) || "Inherit") !== "Inherit")
                    affected += 1;
            });
            Swal.fire({
                title: "Reset module overrides?",
                text: "This will restore inheritance for " + affected + " permission(s) in this module. Cross-module dependents are recalculated after the reset.",
                icon: "warning",
                showCancelButton: true,
                confirmButtonText: "Yes, Reset Module",
                cancelButtonText: "Cancel"
            }).then(function (result) {
                if (!result.value)
                    return;
                $('.js-override-row[data-module-key="' + moduleKey + '"]').each(function () {
                    applyState(String($(this).attr("data-permission-code") || ""), "Inherit");
                });
                recalculate();
            });
        });

        $("#btnResetAllOverrides").on("click", function () {
            Swal.fire({
                title: "Reset all overrides?",
                text: "All explicit Allows and Denies will be removed and inheritance restored. Nothing is saved until you click Save.",
                icon: "warning",
                showCancelButton: true,
                confirmButtonText: "Yes, Reset All",
                cancelButtonText: "Cancel"
            }).then(function (result) {
                if (!result.value)
                    return;
                current.forEach(function (_, code) { applyState(code, "Inherit"); });
                pendingResetAll = true;
                recalculate();
            });
        });

        $("#btnSaveOverrides").on("click", function () {
            if (saving || reloadRequired || !dirty)
                return;
            var payload = buildPayload(pendingResetAll || (originalCodes.length > 0 && payloadIsEmpty()));
            Swal.fire({
                title: "Save permission overrides?",
                text: "These changes apply to this employee only.",
                icon: "question",
                showCancelButton: true,
                confirmButtonText: "Yes, Save",
                cancelButtonText: "Cancel"
            }).then(function (result) {
                if (!result.value)
                    return;
                if (payload.confirmResetAll && payload.overrides.length === 0)
                    postOverrides("/SubUsers/ResetPermissionOverrides", payload);
                else
                    postOverrides("/SubUsers/SavePermissionOverrides", payload);
            });
        });

        window.addEventListener("beforeunload", function (event) {
            if (!dirty || saving)
                return;
            event.preventDefault();
            event.returnValue = "";
        });
    });

    function payloadIsEmpty() {
        var empty = true;
        current.forEach(function (state) {
            if (state === "Allow" || state === "Deny")
                empty = false;
        });
        return empty;
    }
})(jQuery);
