(function ($) {
	"use strict";

	var isCreating = false;

	function matrixApi() {
		return window.AgencyRolePermissionMatrix || null;
	}

	function selectedCodes() {
		var api = matrixApi();
		return api ? api.getSelectedCodes() : [];
	}

	function sourceCodes() {
		var api = matrixApi();
		return api ? api.getSourceCodes() : [];
	}

	function currentDescription() {
		return String($("#Description").val() || "");
	}

	function originalDescription() {
		return String($("#cloneOriginalDescription").val() || "");
	}

	function refreshFormDirty() {
		var nameDirty = String($("#NewRoleName").val() || "").length > 0;
		var descriptionDirty = currentDescription() !== originalDescription();
		window.cloneRoleFormDirty = nameDirty || descriptionDirty;
	}

	function updateCloneCounts(additionalCount, removedCount) {
		var additional = typeof additionalCount === "number" ? additionalCount : 0;
		var removed = typeof removedCount === "number" ? removedCount : 0;
		if (typeof additionalCount !== "number" || typeof removedCount !== "number") {
			var selected = new Set(selectedCodes());
			var source = new Set(sourceCodes());
			additional = 0;
			removed = 0;
			selected.forEach(function (code) {
				if (!source.has(code))
					additional += 1;
			});
			source.forEach(function (code) {
				if (!selected.has(code))
					removed += 1;
			});
		}

		$("#cloneAdditionalPermissionCount").text(additional);
		$("#cloneRemovedPermissionCount").text(removed);
	}

	function nameLooksValid() {
		var name = String($("#NewRoleName").val() || "").trim();
		return name.length > 0 && name.length <= 100;
	}

	function updateCreateState() {
		var api = matrixApi();
		var missingDependencies = api ? api.hasMissingDependencies() : false;
		$("#btnCreateClonedRole").prop("disabled", isCreating || !nameLooksValid() || missingDependencies);
	}

	function setCreatingState(creating) {
		isCreating = creating;
		var api = matrixApi();
		if (api)
			api.setBusy(creating);
		$("#NewRoleName, #Description").prop("disabled", creating);
		$(".js-clone-create-spinner").toggleClass("d-none", !creating);
		updateCreateState();
	}

	function confirmEmptySelection(onConfirm) {
		if (typeof Swal === "undefined") {
			if (window.confirm("The new role will be created without any granted permissions. You can configure permissions later."))
				onConfirm();
			return;
		}

		Swal.fire({
			title: "Create Role Without Permissions?",
			text: "The new role will be created without any granted permissions. You can configure permissions later.",
			icon: "warning",
			showCancelButton: true,
			confirmButtonText: "Yes, Create Role",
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
			title: "Source role changed",
			text: message,
			icon: "warning",
			showCancelButton: true,
			confirmButtonText: "Reload latest configuration",
			cancelButtonText: "Stay on this page"
		}).then(function (result) {
			if (result.value && targetUrl) {
				var api = matrixApi();
				if (api)
					api.allowLeave();
				window.location.href = targetUrl;
			}
		});
	}

	function submitClone(confirmEmpty) {
		if (isCreating)
			return;

		var api = matrixApi();
		if (api && api.hasMissingDependencies()) {
			if (typeof toastr !== "undefined")
				toastr.error("Some selected permissions require additional permissions. Resolve the highlighted items before creating the role.");
			return;
		}

		var $form = $("#frmCloneAgencyRole");
		if ($form.length && typeof $form.valid === "function" && !$form.valid())
			return;

		if (!nameLooksValid()) {
			if (typeof toastr !== "undefined")
				toastr.error("Role name is required.");
			return;
		}

		setCreatingState(true);
		var token = $('input[name="__RequestVerificationToken"]').val();
		$.ajax({
			type: "POST",
			url: $("#cloneRoleUrl").val(),
			contentType: "application/json",
			headers: { RequestVerificationToken: token },
			data: JSON.stringify({
				sourceRoleId: Number.parseInt($("#cloneSourceRoleId").val(), 10) || 0,
				sourceRoleRowVersion: $("#cloneSourceRoleRowVersion").val(),
				newRoleName: String($("#NewRoleName").val() || ""),
				description: currentDescription(),
				selectedPermissionCodes: selectedCodes(),
				confirmCreateWithoutPermissions: confirmEmpty === true,
				catalogVersion: $("#permissionCatalogVersion").val()
			}),
			success: function (response) {
				if (response && response.success) {
					var apiLeave = matrixApi();
					if (apiLeave)
						apiLeave.allowLeave();
					if (typeof toastr !== "undefined")
						toastr.success(response.message || "Role cloned successfully.");
					window.location.href = response.redirectUrl || $("#cloneListingUrl").val();
					return;
				}

				if (typeof toastr !== "undefined")
					toastr.error(response && response.message ? response.message : "Unable to clone the role.");
			},
			error: function (xhr) {
				var response = xhr && xhr.responseJSON ? xhr.responseJSON : null;
				var message = response && response.message ? response.message : "Unable to clone the role.";
				if (xhr && xhr.status === 409) {
					showConcurrencyReload(message, response ? response.redirectUrl : null);
					return;
				}
				if (typeof toastr !== "undefined")
					toastr.error(message);
			},
			complete: function () {
				setCreatingState(false);
			}
		});
	}

	function requestCreate() {
		if (isCreating)
			return;

		if (selectedCodes().length === 0) {
			confirmEmptySelection(function () {
				submitClone(true);
			});
			return;
		}

		submitClone(false);
	}

	$(function () {
		if (!$("#frmCloneAgencyRole").length)
			return;

		refreshFormDirty();
		updateCloneCounts();
		updateCreateState();

		$("#NewRoleName, #Description")
			.off("input.cloneRole change.cloneRole")
			.on("input.cloneRole change.cloneRole", function () {
				refreshFormDirty();
				updateCreateState();
			});

		$(document)
			.off("agencyRolePermissionSelectionChanged.cloneRole")
			.on("agencyRolePermissionSelectionChanged.cloneRole", function (event, additionalCount, removedCount) {
				updateCloneCounts(additionalCount, removedCount);
				updateCreateState();
			});

		$(document)
			.off("click.cloneRole")
			.on("click.cloneRole", "#btnCreateClonedRole", function (event) {
				event.preventDefault();
				requestCreate();
			});
	});
})(jQuery);
