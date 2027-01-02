(function ($) {
	"use strict";

	var savedPermissionCodes = new Set();
	var isSaving = false;
	var allowLeave = false;

	function selectedPermissionCodes() {
		var codes = new Set();
		$(".js-permission-checkbox:checked").each(function () {
			var code = $(this).attr("data-permission-code");
			if (code)
				codes.add(code);
		});
		return codes;
	}

	function setsEqual(left, right) {
		if (left.size !== right.size)
			return false;
		for (var code of left) {
			if (!right.has(code))
				return false;
		}
		return true;
	}

	function countDifferences(currentCodes) {
		var granted = 0;
		var revoked = 0;
		currentCodes.forEach(function (code) {
			if (!savedPermissionCodes.has(code))
				granted += 1;
		});
		savedPermissionCodes.forEach(function (code) {
			if (!currentCodes.has(code))
				revoked += 1;
		});
		return { granted: granted, revoked: revoked };
	}

	function hasUnsavedChanges() {
		return !setsEqual(selectedPermissionCodes(), savedPermissionCodes);
	}

	function updateSelectedPermissionCount() {
		var total = Number.parseInt($("#permissionTotalCount").text(), 10) || 0;
		$("#permissionSelectedCount").text(selectedPermissionCodes().size + " of " + total);
	}

	function updateSaveState() {
		var currentCodes = selectedPermissionCodes();
		var differences = countDifferences(currentCodes);
		var dirty = differences.granted > 0 || differences.revoked > 0;
		$("#btnSavePermissions").prop("disabled", isSaving || !dirty);
		$("#permissionUnsavedIndicator").toggleClass("d-none", !dirty);
		if (dirty) {
			$("#permissionChangeSummary").text("Newly selected: " + differences.granted + "  Removed: " + differences.revoked);
		} else {
			$("#permissionChangeSummary").text("");
		}
		updateSelectedPermissionCount();
	}

	function setSavingState(saving) {
		isSaving = saving;
		$(".js-permission-checkbox").prop("disabled", saving);
		$(".js-permission-save-spinner").toggleClass("d-none", !saving);
		updateSaveState();
	}

	function captureSavedSelection() {
		savedPermissionCodes = selectedPermissionCodes();
		updateSaveState();
	}

	function setAdvancedExpanded($button, isExpanded) {
		var targetSelector = $button.attr("data-target");
		var $panel = targetSelector ? $(targetSelector) : $();
		if (!$panel.length)
			return;

		$panel.toggleClass("d-none", !isExpanded);
		$button.attr("aria-expanded", isExpanded ? "true" : "false");
		$button.find(".js-permission-advanced-icon")
			.toggleClass("fa-chevron-down", !isExpanded)
			.toggleClass("fa-chevron-up", isExpanded);
	}

	function confirmDiscardChanges(onDiscard) {
		if (typeof Swal === "undefined") {
			if (window.confirm("You have unsaved permission changes. Do you want to discard them?"))
				onDiscard();
			return;
		}

		Swal.fire({
			title: "Unsaved changes",
			text: "You have unsaved permission changes. Do you want to discard them?",
			icon: "warning",
			showCancelButton: true,
			confirmButtonText: "Discard Changes",
			cancelButtonText: "Continue Editing"
		}).then(function (result) {
			if (result.value)
				onDiscard();
		});
	}

	function confirmRemoveAll(onConfirm) {
		if (typeof Swal === "undefined") {
			if (window.confirm("All configured permissions will be removed from this role. Do you want to continue?"))
				onConfirm();
			return;
		}

		Swal.fire({
			title: "Remove All Permissions?",
			text: "All configured permissions will be removed from this role. Do you want to continue?",
			icon: "warning",
			showCancelButton: true,
			confirmButtonText: "Yes, Remove All",
			cancelButtonText: "Cancel"
		}).then(function (result) {
			if (result.value)
				onConfirm();
		});
	}

	function showConcurrencyReload(message, reloadUrl) {
		var targetUrl = reloadUrl || $("#permissionReloadUrl").val();
		if (typeof Swal === "undefined") {
			toastr.error(message);
			return;
		}

		Swal.fire({
			title: "Permissions changed",
			text: message,
			icon: "warning",
			showCancelButton: true,
			confirmButtonText: "Reload latest permissions",
			cancelButtonText: "Stay on this page"
		}).then(function (result) {
			if (result.value && targetUrl) {
				allowLeave = true;
				window.location.href = targetUrl;
			}
		});
	}

	function savePermissions(confirmRemoveAllSelection) {
		if (isSaving)
			return;

		var currentCodes = selectedPermissionCodes();
		if (setsEqual(currentCodes, savedPermissionCodes))
			return;

		setSavingState(true);
		var token = $('input[name="__RequestVerificationToken"]').val();
		$.ajax({
			type: "POST",
			url: $("#permissionSaveUrl").val(),
			contentType: "application/json",
			headers: { RequestVerificationToken: token },
			data: JSON.stringify({
				roleId: Number.parseInt($("#permissionRoleId").val(), 10) || 0,
				rowVersion: $("#permissionRowVersion").val(),
				selectedPermissionCodes: Array.from(currentCodes),
				confirmRemoveAll: confirmRemoveAllSelection === true,
				catalogVersion: $("#permissionCatalogVersion").val()
			}),
			success: function (response) {
				if (response && response.success) {
					if (response.rowVersion)
						$("#permissionRowVersion").val(response.rowVersion);
					captureSavedSelection();
					if (typeof toastr !== "undefined")
						toastr.success(response.message || "Role permissions saved successfully.");
					return;
				}

				if (typeof toastr !== "undefined")
					toastr.error(response && response.message ? response.message : "Unable to save role permissions.");
			},
			error: function (xhr) {
				var response = xhr && xhr.responseJSON ? xhr.responseJSON : null;
				var message = response && response.message ? response.message : "Unable to save role permissions.";
				if (xhr && (xhr.status === 409 || (response && response.reloadUrl))) {
					showConcurrencyReload(message, response ? response.reloadUrl : null);
					return;
				}
				if (typeof toastr !== "undefined")
					toastr.error(message);
			},
			complete: function () {
				setSavingState(false);
			}
		});
	}

	function requestSave() {
		if (isSaving)
			return;

		var currentCodes = selectedPermissionCodes();
		if (savedPermissionCodes.size > 0 && currentCodes.size === 0) {
			confirmRemoveAll(function () {
				savePermissions(true);
			});
			return;
		}

		savePermissions(false);
	}

	function bindPermissionMatrix() {
		$(document)
			.off("change.rolePermissions")
			.on("change.rolePermissions", ".js-permission-checkbox", function () {
				if (isSaving)
					return;
				updateSaveState();
			});

		$(document)
			.off("click.rolePermissions")
			.on("click.rolePermissions", ".js-permission-advanced", function (event) {
				event.preventDefault();
				var $button = $(this);
				var isExpanded = $button.attr("aria-expanded") === "true";
				setAdvancedExpanded($button, !isExpanded);
			})
			.on("keydown.rolePermissions", ".js-permission-advanced", function (event) {
				if (event.key !== "Enter" && event.key !== " ")
					return;
				event.preventDefault();
				$(this).trigger("click");
			})
			.on("click.rolePermissions", "#btnSavePermissions", function (event) {
				event.preventDefault();
				requestSave();
			})
			.on("click.rolePermissions", ".js-permission-leave", function (event) {
				if (allowLeave || !hasUnsavedChanges())
					return;

				event.preventDefault();
				var targetUrl = $(this).attr("href");
				confirmDiscardChanges(function () {
					allowLeave = true;
					window.location.href = targetUrl;
				});
			});
	}

	function bindLeaveProtection() {
		window.addEventListener("beforeunload", function (event) {
			if (allowLeave || !hasUnsavedChanges())
				return;
			event.preventDefault();
			event.returnValue = "";
		});
	}

	function initPermissionTooltips() {
		if (typeof $.fn.tooltip === "function")
			$('#permissionMatrix [data-toggle="tooltip"]').tooltip();
	}

	$(function () {
		if (!$("#permissionMatrix").length)
			return;

		bindPermissionMatrix();
		bindLeaveProtection();
		initPermissionTooltips();
		captureSavedSelection();
	});
})(jQuery);
