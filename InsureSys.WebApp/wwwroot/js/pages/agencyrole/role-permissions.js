(function ($) {
	"use strict";

	var savedPermissionCodes = new Set();
	var selectedCodes = new Set();
	var requiredPermissions = new Map();
	var dependentPermissions = new Map();
	var permissionMeta = new Map();
	var modulePermissions = new Map();
	var actionPermissions = new Map();
	var matchingCodes = new Set();
	var searchActive = false;
	var isSaving = false;
	var allowLeave = false;
	var isApplying = false;
	var searchTimer = null;
	var isCloneMode = false;

	function readMetadata() {
		var raw = $("#permissionDependencyData").text();
		if (!raw)
			return;

		var payload;
		try {
			payload = JSON.parse(raw);
		} catch (error) {
			payload = null;
		}
		if (!payload)
			return;

		var required = payload.requiredPermissions || {};
		Object.keys(required).forEach(function (code) {
			var prerequisites = required[code] || [];
			requiredPermissions.set(code, prerequisites.slice());
			prerequisites.forEach(function (prerequisite) {
				if (!dependentPermissions.has(prerequisite))
					dependentPermissions.set(prerequisite, []);
				dependentPermissions.get(prerequisite).push(code);
			});
		});

		var permissions = payload.permissions || {};
		Object.keys(permissions).forEach(function (code) {
			var item = permissions[code] || {};
			permissionMeta.set(code, item);
			if (!modulePermissions.has(item.moduleKey))
				modulePermissions.set(item.moduleKey, []);
			modulePermissions.get(item.moduleKey).push(code);
			if (item.category === "Standard") {
				if (!actionPermissions.has(item.action))
					actionPermissions.set(item.action, []);
				actionPermissions.get(item.action).push(code);
			}
		});
	}

	function checkboxFor(code) {
		return $('.js-permission-checkbox[data-permission-code="' + code + '"]');
	}

	function collectCheckedCodes() {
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
		if (!setsEqual(selectedCodes, savedPermissionCodes))
			return true;
		return isCloneMode && window.cloneRoleFormDirty === true;
	}

	function collectTransitive(startCodes, lookup) {
		var collected = new Set();
		var pending = startCodes.slice();
		while (pending.length) {
			var current = pending.pop();
			var nextCodes = lookup.get(current) || [];
			nextCodes.forEach(function (next) {
				if (collected.has(next))
					return;
				collected.add(next);
				pending.push(next);
			});
		}
		return collected;
	}

	function moduleName(moduleKey) {
		var $row = $('.permission-module-row[data-module-key="' + moduleKey + '"]');
		return $row.attr("data-module-name") || moduleKey;
	}

	function showFeedback(message) {
		if (!message)
			return;
		if (typeof toastr !== "undefined")
			toastr.info(message);
	}

	function highlightCodes(codes) {
		$(".js-permission-checkbox").closest("label").removeClass("permission-auto-changed");
		codes.forEach(function (code) {
			checkboxFor(code).closest("label").addClass("permission-auto-changed");
		});
		window.setTimeout(function () {
			$(".permission-auto-changed").removeClass("permission-auto-changed");
		}, 1600);
	}

	function applySelection(nextCodes, changedCodes) {
		isApplying = true;
		selectedCodes = new Set(nextCodes);
		$(".js-permission-checkbox").each(function () {
			var code = $(this).attr("data-permission-code");
			$(this).prop("checked", selectedCodes.has(code));
		});
		isApplying = false;
		refreshMissingDependencyMarks();
		updateAggregateStates();
		updateSaveState();
		if (changedCodes && changedCodes.length)
			highlightCodes(changedCodes);
	}

	function refreshMissingDependencyMarks() {
		$(".js-permission-checkbox").each(function () {
			var code = $(this).attr("data-permission-code");
			var missing = false;
			if (selectedCodes.has(code)) {
				collectTransitive([code], requiredPermissions).forEach(function (required) {
					if (!selectedCodes.has(required))
						missing = true;
				});
			}
			$(this).closest("label").toggleClass("permission-missing-dependency", missing);
		});
		$("#permissionDependencyWarning").toggleClass("d-none", !hasMissingDependencies());
	}

	function hasMissingDependencies() {
		for (var code of selectedCodes) {
			var required = collectTransitive([code], requiredPermissions);
			for (var prerequisite of required) {
				if (!selectedCodes.has(prerequisite))
					return true;
			}
		}
		return false;
	}

	function scopeCodes() {
		if (!searchActive)
			return Array.from(permissionMeta.keys());
		return Array.from(matchingCodes);
	}

	function setTriState($checkbox, selectedCount, totalCount) {
		if (!$checkbox.length)
			return;
		if (totalCount === 0 || selectedCount === 0) {
			$checkbox.prop("checked", false);
			$checkbox.prop("indeterminate", false);
			return;
		}
		if (selectedCount === totalCount) {
			$checkbox.prop("checked", true);
			$checkbox.prop("indeterminate", false);
			return;
		}
		$checkbox.prop("checked", false);
		$checkbox.prop("indeterminate", true);
	}

	function updateAggregateStates() {
		var scoped = scopeCodes();
		var selectedInScope = scoped.filter(function (code) { return selectedCodes.has(code); }).length;
		setTriState($("#chkSelectAllPermissions"), selectedInScope, scoped.length);
		$("#permissionSelectAllLabel").text(searchActive ? "Select All Matching Permissions" : "Select All");
		$("#permissionSearchCount").toggleClass("d-none", !searchActive)
			.text(searchActive ? matchingCodes.size + " matching permissions" : "");

		modulePermissions.forEach(function (codes, moduleKey) {
			var scopedModule = codes.filter(function (code) {
				return !searchActive || matchingCodes.has(code);
			});
			var selectedCount = scopedModule.filter(function (code) { return selectedCodes.has(code); }).length;
			setTriState($('.js-permission-module[data-module-key="' + moduleKey + '"]'), selectedCount, scopedModule.length);
			var totalSelected = codes.filter(function (code) { return selectedCodes.has(code); }).length;
			$('.js-permission-module-count[data-module-key="' + moduleKey + '"]').text("(" + totalSelected + "/" + codes.length + ")");
		});

		actionPermissions.forEach(function (codes, action) {
			var scopedAction = codes.filter(function (code) {
				return !searchActive || matchingCodes.has(code);
			});
			var selectedCount = scopedAction.filter(function (code) { return selectedCodes.has(code); }).length;
			setTriState($('.js-permission-column[data-permission-action="' + action + '"]'), selectedCount, scopedAction.length);
		});
	}

	function updateSelectedPermissionCount() {
		var total = Number.parseInt($("#permissionTotalCount").text(), 10) || 0;
		var text = selectedCodes.size + " of " + total;
		$("#permissionSelectedCount").text(text);
		$("#permissionToolbarSelectedCount").text(text);
	}

	function updateSaveState() {
		var differences = countDifferences(selectedCodes);
		var dirty = differences.granted > 0 || differences.revoked > 0;
		if (!isCloneMode)
			$("#btnSavePermissions").prop("disabled", isSaving || !dirty);
		$("#permissionUnsavedIndicator").toggleClass("d-none", !dirty);
		$("#permissionToolbarUnsaved").toggleClass("d-none", !dirty);
		if (dirty) {
			$("#permissionChangeSummary").text("Newly selected: " + differences.granted + "  Removed: " + differences.revoked);
		} else {
			$("#permissionChangeSummary").text("");
		}
		updateSelectedPermissionCount();
		if (isCloneMode)
			$(document).trigger("agencyRolePermissionSelectionChanged", [differences.granted, differences.revoked, selectedCodes.size]);
	}

	function setSavingState(saving) {
		isSaving = saving;
		$(".js-permission-checkbox, .js-permission-module, .js-permission-column, #chkSelectAllPermissions").prop("disabled", saving);
		$(".js-permission-save-spinner").toggleClass("d-none", !saving);
		updateSaveState();
	}

	function captureSavedSelection() {
		selectedCodes = collectCheckedCodes();
		savedPermissionCodes = new Set(selectedCodes);
		refreshMissingDependencyMarks();
		updateAggregateStates();
		updateSaveState();
	}

	function addWithPrerequisites(targetCodes) {
		var next = new Set(selectedCodes);
		var autoSelected = [];
		targetCodes.forEach(function (code) {
			if (!next.has(code)) {
				next.add(code);
			}
			collectTransitive([code], requiredPermissions).forEach(function (required) {
				if (!next.has(required)) {
					next.add(required);
					autoSelected.push(required);
				}
			});
		});
		return { next: next, autoSelected: autoSelected };
	}

	function removeWithDependents(targetCodes) {
		var next = new Set(selectedCodes);
		var autoCleared = [];
		targetCodes.forEach(function (code) {
			if (next.has(code))
				next.delete(code);
			collectTransitive([code], dependentPermissions).forEach(function (dependent) {
				if (next.has(dependent)) {
					next.delete(dependent);
					autoCleared.push(dependent);
				}
			});
		});
		return { next: next, autoCleared: autoCleared };
	}

	function hiddenDependentsOutsideScope(clearedCodes, scope) {
		var hidden = [];
		clearedCodes.forEach(function (code) {
			collectTransitive([code], dependentPermissions).forEach(function (dependent) {
				if (selectedCodes.has(dependent) && !scope.includes(dependent) && !hidden.includes(dependent))
					hidden.push(dependent);
			});
		});
		return hidden;
	}

	function confirmScopedRemoval(hiddenDependents, onConfirm) {
		if (!hiddenDependents.length) {
			onConfirm();
			return;
		}

		var moduleKeys = [];
		hiddenDependents.forEach(function (code) {
			var meta = permissionMeta.get(code);
			if (meta && !moduleKeys.includes(meta.moduleKey))
				moduleKeys.push(meta.moduleKey);
		});
		var moduleLabels = moduleKeys.map(moduleName).join(", ");
		var message = hiddenDependents.length + " dependent permissions outside the current selection will also be cleared"
			+ (moduleLabels ? " in " + moduleLabels : "") + ".";

		if (typeof Swal === "undefined") {
			if (window.confirm(message + " Continue?"))
				onConfirm();
			return;
		}

		Swal.fire({
			title: "Clear dependent permissions?",
			text: message,
			icon: "warning",
			showCancelButton: true,
			confirmButtonText: "Clear permissions",
			cancelButtonText: "Cancel"
		}).then(function (result) {
			if (result.value)
				onConfirm();
			else
				updateAggregateStates();
		});
	}

	function applyAdd(targetCodes) {
		var result = addWithPrerequisites(targetCodes);
		applySelection(result.next, result.autoSelected);
		if (result.autoSelected.length > 0)
			showFeedback(result.autoSelected.length + " required permissions were selected automatically.");
	}

	function applyRemove(targetCodes, scope, confirmHiddenDependents) {
		var finishRemove = function () {
			var result = removeWithDependents(targetCodes);
			applySelection(result.next, result.autoCleared);
			if (result.autoCleared.length === 1)
				showFeedback("1 dependent permission was cleared.");
			else if (result.autoCleared.length > 1)
				showFeedback(result.autoCleared.length + " dependent permissions were cleared.");
		};

		if (!confirmHiddenDependents) {
			finishRemove();
			return;
		}

		var hidden = hiddenDependentsOutsideScope(targetCodes, scope || targetCodes);
		confirmScopedRemoval(hidden, finishRemove);
	}

	function matchesSearch(code, query) {
		var meta = permissionMeta.get(code) || {};
		var moduleLabel = moduleName(meta.moduleKey);
		return [code, meta.displayName, meta.description, moduleLabel]
			.filter(Boolean)
			.some(function (value) {
				return String(value).toLowerCase().includes(query);
			});
	}

	function applySearch() {
		var query = String($("#txtPermissionSearch").val() || "").trim().toLowerCase();
		searchActive = query.length > 0;
		matchingCodes = new Set();
		$(".permission-search-match").removeClass("permission-search-match");

		if (!searchActive) {
			$(".permission-module-row, .permission-advanced-row, .permission-group-row, .js-permission-advanced-item").removeClass("d-none");
			$(".permission-advanced-row").each(function () {
				var panelId = $(this).attr("id");
				var expanded = $('.js-permission-advanced[data-target="#' + panelId + '"]').attr("aria-expanded") === "true";
				$(this).toggleClass("d-none", !expanded);
			});
			$("#permissionSearchEmpty").addClass("d-none");
			updateAggregateStates();
			return;
		}

		var moduleMatched = new Set();
		permissionMeta.forEach(function (meta, code) {
			var moduleLabel = String(moduleName(meta.moduleKey) || "").toLowerCase();
			if (moduleLabel.includes(query))
				moduleMatched.add(meta.moduleKey);
			if (matchesSearch(code, query) || moduleMatched.has(meta.moduleKey))
				matchingCodes.add(code);
		});

		$(".permission-module-row").each(function () {
			var moduleKey = $(this).attr("data-module-key");
			var moduleCodes = modulePermissions.get(moduleKey) || [];
			var visible = moduleCodes.some(function (code) { return matchingCodes.has(code); });
			$(this).toggleClass("d-none", !visible);
			var $advanced = $("#advanced-" + moduleKey);
			if (!$advanced.length)
				return;

			var advancedMatch = moduleCodes.some(function (code) {
				var meta = permissionMeta.get(code) || {};
				return matchingCodes.has(code) && meta.category === "Advanced";
			});
			if (visible && (moduleMatched.has(moduleKey) || advancedMatch)) {
				setAdvancedExpanded($('.js-permission-advanced[data-module-key="' + moduleKey + '"]'), true);
			}
			$advanced.toggleClass("d-none", !visible || $('.js-permission-advanced[data-module-key="' + moduleKey + '"]').attr("aria-expanded") !== "true");
		});

		$(".js-permission-advanced-item").each(function () {
			var code = $(this).attr("data-permission-code");
			var visible = matchingCodes.has(code);
			$(this).toggleClass("d-none", searchActive && !visible && !moduleMatched.has($(this).attr("data-module-key")));
			if (visible)
				$(this).addClass("permission-search-match");
		});

		$(".js-permission-checkbox").each(function () {
			var code = $(this).attr("data-permission-code");
			if (matchingCodes.has(code))
				$(this).closest("label").addClass("permission-search-match");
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
			$(this).toggleClass("d-none", !visible);
		});

		$("#permissionSearchEmpty").toggleClass("d-none", matchingCodes.size > 0);
		updateAggregateStates();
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

	function setAllAdvanced(isExpanded) {
		$(".js-permission-advanced").each(function () {
			var $button = $(this);
			var moduleKey = $button.attr("data-module-key");
			if (searchActive) {
				var moduleCodes = modulePermissions.get(moduleKey) || [];
				var visible = moduleCodes.some(function (code) { return matchingCodes.has(code); });
				if (!visible)
					return;
			}
			setAdvancedExpanded($button, isExpanded);
		});
	}

	function confirmDialog(options, onConfirm, onCancel) {
		if (typeof Swal === "undefined") {
			if (window.confirm(options.text))
				onConfirm();
			else if (typeof onCancel === "function")
				onCancel();
			return;
		}

		Swal.fire({
			title: options.title,
			text: options.text,
			icon: "warning",
			showCancelButton: true,
			confirmButtonText: options.confirmButtonText,
			cancelButtonText: options.cancelButtonText
		}).then(function (result) {
			if (result.value)
				onConfirm();
			else if (typeof onCancel === "function")
				onCancel();
		});
	}

	function confirmDiscardChanges(onDiscard) {
		confirmDialog({
			title: "Unsaved changes",
			text: isCloneMode
				? "You have unsaved changes. Do you want to discard the new role configuration?"
				: "You have unsaved permission changes. Do you want to discard them?",
			confirmButtonText: "Discard Changes",
			cancelButtonText: "Continue Editing"
		}, onDiscard);
	}

	function confirmRemoveAll(onConfirm) {
		confirmDialog({
			title: "Remove All Permissions?",
			text: "All configured permissions will be removed from this role. Do you want to continue?",
			confirmButtonText: "Yes, Remove All",
			cancelButtonText: "Cancel"
		}, onConfirm);
	}

	function showConcurrencyReload(message, reloadUrl, options) {
		var targetUrl = reloadUrl || $("#permissionReloadUrl").val();
		var dialog = options || {};
		if (typeof Swal === "undefined") {
			toastr.error(message);
			return;
		}

		confirmDialog({
			title: dialog.title || "Permissions changed",
			text: message,
			confirmButtonText: dialog.confirmButtonText || "Reload latest permissions",
			cancelButtonText: dialog.cancelButtonText || "Stay on this page"
		}, function () {
			if (!targetUrl)
				return;
			allowLeave = true;
			window.location.href = targetUrl;
		});
	}

	function savePermissions(confirmRemoveAllSelection) {
		if (isSaving)
			return;

		if (setsEqual(selectedCodes, savedPermissionCodes))
			return;

		if (hasMissingDependencies()) {
			if (typeof toastr !== "undefined")
				toastr.error("Some selected permissions require additional permissions. Resolve the highlighted items before saving.");
			return;
		}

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
				selectedPermissionCodes: Array.from(selectedCodes),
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
				if (xhr && xhr.status === 409) {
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

		if (savedPermissionCodes.size > 0 && selectedCodes.size === 0) {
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
				if (isSaving || isApplying)
					return;
				var code = $(this).attr("data-permission-code");
				if (!code)
					return;
				if ($(this).is(":checked"))
					applyAdd([code]);
				else
					applyRemove([code], searchActive ? scopeCodes() : [code], searchActive);
			})
			.on("change.rolePermissions", "#chkSelectAllPermissions", function () {
				if (isSaving || isApplying)
					return;
				var scoped = scopeCodes();
				if ($(this).is(":checked") || $(this).prop("indeterminate"))
					applyAdd(scoped);
				else
					applyRemove(scoped, scoped, true);
			})
			.on("change.rolePermissions", ".js-permission-module", function () {
				if (isSaving || isApplying)
					return;
				var moduleKey = $(this).attr("data-module-key");
				var codes = (modulePermissions.get(moduleKey) || []).filter(function (code) {
					return !searchActive || matchingCodes.has(code);
				});
				if ($(this).is(":checked") || $(this).prop("indeterminate"))
					applyAdd(codes);
				else
					applyRemove(codes, codes, true);
			})
			.on("change.rolePermissions", ".js-permission-column", function () {
				if (isSaving || isApplying)
					return;
				var action = $(this).attr("data-permission-action");
				var codes = (actionPermissions.get(action) || []).filter(function (code) {
					return !searchActive || matchingCodes.has(code);
				});
				if ($(this).is(":checked") || $(this).prop("indeterminate"))
					applyAdd(codes);
				else
					applyRemove(codes, codes, true);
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
			})
			.on("click.rolePermissions", "#btnExpandAllPermissions", function (event) {
				event.preventDefault();
				setAllAdvanced(true);
			})
			.on("click.rolePermissions", "#btnCollapseAllPermissions", function (event) {
				event.preventDefault();
				setAllAdvanced(false);
			})
			.on("click.rolePermissions", "#btnClearPermissionSearch", function (event) {
				event.preventDefault();
				$("#txtPermissionSearch").val("");
				applySearch();
			})
			.on("click.rolePermissions", "#btnResolveMissingDependencies", function (event) {
				event.preventDefault();
				var missing = [];
				selectedCodes.forEach(function (code) {
					collectTransitive([code], requiredPermissions).forEach(function (required) {
						if (!selectedCodes.has(required) && !missing.includes(required))
							missing.push(required);
					});
				});
				applyAdd(missing);
			});

		$("#txtPermissionSearch")
			.off("input.rolePermissions")
			.on("input.rolePermissions", function () {
				window.clearTimeout(searchTimer);
				searchTimer = window.setTimeout(applySearch, 150);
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

	window.AgencyRolePermissionMatrix = {
		getSelectedCodes: function () {
			return Array.from(selectedCodes);
		},
		getSourceCodes: function () {
			return Array.from(savedPermissionCodes);
		},
		hasMissingDependencies: hasMissingDependencies,
		setBusy: setSavingState,
		allowLeave: function () {
			allowLeave = true;
		},
		confirmDialog: confirmDialog,
		showConcurrencyReload: showConcurrencyReload
	};

	$(function () {
		if (!$("#permissionMatrix").length)
			return;

		isCloneMode = $("#permissionPageMode").val() === "clone";
		readMetadata();
		bindPermissionMatrix();
		bindLeaveProtection();
		initPermissionTooltips();
		captureSavedSelection();
	});
})(jQuery);
