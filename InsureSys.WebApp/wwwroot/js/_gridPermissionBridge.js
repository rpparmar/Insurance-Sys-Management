/**
 * Opt-in DataTables permission bridge.
 * A table without data-ins-grid-protected="true" stays on the legacy path.
 * Capability flags are presentation only. The server still authorizes every write.
 */
(function (window, $) {
	"use strict";

	var PROTECTED_ATTR = "data-ins-grid-protected";
	var CAN_EDIT_ATTR = "data-ins-can-edit";
	var CAN_DELETE_ATTR = "data-ins-can-delete";
	var JSON_CLASS = "ins-grid-capabilities";
	var JSON_TARGET_ATTR = "data-ins-grid-target";
	var ENABLED_TEXT = "true";
	var NOTICE_ATTR = "data-ins-grid-notice";

	var messages = {
		unauthenticated: "Your session has expired. Sign in again, then reload this page.",
		forbidden: "You do not have permission to perform this operation.",
		unavailable: "Permission lookup is temporarily unavailable. Reload the page and try again.",
		viewLost: "You no longer have permission to view this list. Reload the page.",
		network: "The request could not be completed. Check your connection and reload the page.",
		deleteFailed: "The record could not be deleted.",
		setup: "This list cannot show actions until it is reloaded."
	};

	function encodeGridPermissionText(value) {
		return String(value == null ? "" : value)
			.replace(/&/g, "&amp;")
			.replace(/"/g, "&quot;")
			.replace(/</g, "&lt;")
			.replace(/>/g, "&gt;");
	}

	function isExactEnabledText(value) {
		return value === ENABLED_TEXT;
	}

	function isSafeRelativeUrl(url) {
		if (typeof url !== "string" || url.length === 0) {
			return false;
		}
		if (url.charAt(0) !== "/") {
			return false;
		}
		if (url.indexOf("//") === 0 || url.indexOf("\\") !== -1) {
			return false;
		}
		return true;
	}

	function deniedCapabilities(optedIn) {
		return {
			optedIn: !!optedIn,
			setupValid: false,
			canEdit: false,
			canDelete: false
		};
	}

	function readJsonCapabilities(tableSelector) {
		var blocks = document.querySelectorAll("script." + JSON_CLASS + "[" + JSON_TARGET_ATTR + "]");
		var matched = null;
		for (var i = 0; i < blocks.length; i++) {
			if (blocks[i].getAttribute(JSON_TARGET_ATTR) === tableSelector) {
				matched = blocks[i];
				break;
			}
		}
		if (!matched) {
			return null;
		}

		var parsed;
		try {
			parsed = JSON.parse(matched.textContent || "");
		} catch (err) {
			return deniedCapabilities(true);
		}

		if (!parsed || typeof parsed !== "object" || Array.isArray(parsed) || parsed.optedIn !== true) {
			return deniedCapabilities(true);
		}

		return {
			optedIn: true,
			setupValid: true,
			canEdit: parsed.canEdit === true,
			canDelete: parsed.canDelete === true
		};
	}

	function readAttributeCapabilities(table) {
		if (!table) {
			return deniedCapabilities(true);
		}

		return {
			optedIn: true,
			setupValid: true,
			canEdit: isExactEnabledText(table.getAttribute(CAN_EDIT_ATTR)),
			canDelete: isExactEnabledText(table.getAttribute(CAN_DELETE_ATTR))
		};
	}

	/**
	 * Reads the page projection for one table.
	 * Legacy tables return optedIn false and must keep their current renderer.
	 */
	function readGridCapabilities(tableSelector) {
		var table = document.querySelector(tableSelector);
		if (!table || !isExactEnabledText(table.getAttribute(PROTECTED_ATTR))) {
			return {
				optedIn: false,
				setupValid: true,
				canEdit: false,
				canDelete: false
			};
		}

		var jsonCapabilities = readJsonCapabilities(tableSelector);
		if (jsonCapabilities) {
			return jsonCapabilities;
		}

		return readAttributeCapabilities(table);
	}

	function isProtectedGrid(tableSelector) {
		return readGridCapabilities(tableSelector).optedIn === true;
	}

	function rowAllowsAction(row, eligibility) {
		if (typeof eligibility !== "function") {
			return true;
		}
		return eligibility(row) === true;
	}

	/**
	 * Renders Edit and Delete independently for an opted-in grid.
	 * builders.edit and builders.delete must return already encoded HTML or an empty string.
	 */
	function renderProtectedGridActions(tableSelector, row, builders) {
		var capabilities = readGridCapabilities(tableSelector);
		if (!capabilities.optedIn) {
			return typeof builders.legacy === "function" ? builders.legacy(row) : "";
		}
		if (!capabilities.setupValid) {
			return "";
		}

		var html = "";
		if (capabilities.canEdit && rowAllowsAction(row, builders.isEditEligible) && typeof builders.edit === "function") {
			html += builders.edit(row) || "";
		}
		if (capabilities.canDelete && rowAllowsAction(row, builders.isDeleteEligible) && typeof builders.delete === "function") {
			html += builders.delete(row) || "";
		}
		return html;
	}

	function clearGridProcessing(tableSelector, loadingHostSelector) {
		// The binder owns in-flight requests, including while a delete is pending.
		if ($(tableSelector).data("listingGrid")) return;
		$(tableSelector).closest(".dataTables_wrapper").find(".dataTables_processing").hide();
		if (loadingHostSelector) {
			var $host = $(loadingHostSelector);
			$host.removeClass("is-loading");
			$host.find(".dt-listing-overlay").attr("aria-busy", "false").attr("aria-hidden", "true");
		}
	}

	function showGridNotice(tableSelector, message) {
		if (typeof toastr !== "undefined" && typeof toastr.error === "function") {
			toastr.error(message);
		}
		var table = document.querySelector(tableSelector);
		if (table) {
			table.setAttribute(NOTICE_ATTR, message);
		}
	}

	function clearSensitiveRows(tableSelector) {
		if (!$.fn.DataTable || !$.fn.DataTable.isDataTable(tableSelector)) {
			$(tableSelector).find("tbody").empty();
			return;
		}
		// A server-side draw would issue the same forbidden request again.
		var grid = $(tableSelector).data("listingGrid");
		if (grid) grid.cancel();
		$(tableSelector).DataTable().clear();
		$(tableSelector).find("tbody").empty();
	}

	function parseFailureOutcome(xhr) {
		var status = xhr && xhr.status ? xhr.status : 0;
		var outcome = "";
		var contentType = xhr && xhr.getResponseHeader ? (xhr.getResponseHeader("Content-Type") || "") : "";
		if (xhr && xhr.responseJSON && typeof xhr.responseJSON.outcome === "string") {
			outcome = xhr.responseJSON.outcome;
		} else if (xhr && typeof xhr.responseText === "string" && contentType.indexOf("application/json") !== -1) {
			try {
				var parsed = JSON.parse(xhr.responseText);
				if (parsed && typeof parsed.outcome === "string") {
					outcome = parsed.outcome;
				}
			} catch (err) {
				outcome = "";
			}
		}

		if (status === 401 || outcome === "unauthenticated") {
			return "unauthenticated";
		}
		if (status === 503 || outcome === "unavailable") {
			return "unavailable";
		}
		if (status === 403 || outcome === "forbidden") {
			return "forbidden";
		}
		if (status === 0) {
			return "network";
		}
		return "network";
	}

	function looksLikeLoginHtml(xhr) {
		var text = xhr && typeof xhr.responseText === "string" ? xhr.responseText : "";
		var contentType = xhr && xhr.getResponseHeader ? (xhr.getResponseHeader("Content-Type") || "") : "";
		if (contentType.indexOf("text/html") !== -1) {
			return true;
		}
		return /<html|login|sign in/i.test(text);
	}

	/**
	 * Handles a failed opted-in grid or mutation request.
	 * Does not treat the failure as a successful empty dataset.
	 */
	function handleProtectedGridFailure(tableSelector, xhr, options) {
		options = options || {};
		clearGridProcessing(tableSelector, options.loadingHostSelector);

		var kind = looksLikeLoginHtml(xhr) ? "unauthenticated" : parseFailureOutcome(xhr);
		if (kind === "unauthenticated") {
			clearSensitiveRows(tableSelector);
			showGridNotice(tableSelector, messages.unauthenticated);
			return kind;
		}
		if (kind === "forbidden") {
			if (options.clearRowsOnForbidden !== false) {
				clearSensitiveRows(tableSelector);
				showGridNotice(tableSelector, options.viewLost ? messages.viewLost : messages.forbidden);
			} else {
				showGridNotice(tableSelector, messages.forbidden);
			}
			return kind;
		}
		if (kind === "unavailable") {
			showGridNotice(tableSelector, messages.unavailable);
			return kind;
		}

		showGridNotice(tableSelector, messages.network);
		return kind;
	}

	function readAntiForgeryToken() {
		var tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');
		return tokenInput ? tokenInput.value : "";
	}

	/**
	 * Confirms and posts a protected delete. A failed response never removes the row as success.
	 */
	function deleteProtectedGridRow(options) {
		options = options || {};
		var tableSelector = options.tableSelector;
		var capabilities = readGridCapabilities(tableSelector);
		if (!capabilities.optedIn || !capabilities.setupValid || capabilities.canDelete !== true) {
			showGridNotice(tableSelector, messages.forbidden);
			return;
		}

		var recordId = options.id;
		var controllerName = options.controllerName;
		if (recordId == null || !controllerName) {
			showGridNotice(tableSelector, messages.forbidden);
			return;
		}

		return Swal.fire({
			title: globalconst.deleteConfirmMsg,
			text: globalconst.deleteConscentMsg,
			icon: "warning",
			showCancelButton: true,
			cancelButtonText: globalconst.cancelBtnTitle,
			confirmButtonText: globalconst.cancelBtnInnerText
		}).then(function (result) {
			if (!result.value) {
				return;
			}

			var deleteUrl = "/" + encodeURIComponent(controllerName) + "/Delete?Id=" + encodeURIComponent(recordId);
			if (!isSafeRelativeUrl(deleteUrl.split("?")[0])) {
				showGridNotice(tableSelector, messages.forbidden);
				return;
			}

			var token = readAntiForgeryToken();
			return $.ajax({
				type: options.httpMethod === "POST" ? "POST" : "DELETE",
				url: deleteUrl,
				contentType: "application/json; charset=utf-8",
				headers: token ? { RequestVerificationToken: token } : {},
				dataType: "json",
				success: function (deleted) {
					if (deleted !== true) {
						showGridNotice(tableSelector, messages.deleteFailed);
						return;
					}

					Swal.fire({
						position: "top-right",
						icon: "success",
						title: "" + (options.recordLabel || "") + " " + globalconst.deleteSuccessMsg,
						showConfirmButton: false
					});
					setTimeout(function () {
						window.location.reload();
					}, 1500);
				},
				error: function (xhr) {
					if (xhr.status === 404 || xhr.status === 409) {
						showGridNotice(tableSelector, messages.deleteFailed);
						return;
					}

					if (options.recheckViewOnForbidden === true && xhr.status === 403
						&& $.fn.dataTable.isDataTable(tableSelector)) {
						$(tableSelector).DataTable().ajax.reload(function () {
							showGridNotice(tableSelector, messages.forbidden);
						}, false);
						return;
					}

					handleProtectedGridFailure(tableSelector, xhr, {
						clearRowsOnForbidden: false,
						viewLost: false
					});
				}
			});
		});
	}

	// Unobtrusive validation handles successful duplicate checks. Finish failed requests
	// explicitly so an expired session cannot leave a form waiting on validation.
	function bindMasterRemoteValidation(formSelector) {
		var validator = $(formSelector).data("validator");
		if (!validator) return;

		$(formSelector).find("[data-val-remote]").each(function () {
			var field = this;
			var rule = $(field).rules().remote;
			if (!rule || typeof rule !== "object") return;

			rule.error = function (xhr, status) {
				if (status === "abort") return;

				var kind = parseFailureOutcome(xhr);
				var errors = {};
				errors[field.name] = messages[kind] || "This value could not be validated. Try again.";
				validator.previousValue(field, "remote").old = null;
				validator.invalid[field.name] = true;
				validator.showErrors(errors);
				validator.stopRequest(field, false);
			};
		});
	}

	function buildProtectedEditLink(href, title) {
		if (!isSafeRelativeUrl(href)) {
			return "";
		}
		return '<a href="' + encodeGridPermissionText(href) + '" class="btn btn-sm btn-icon btn-lg-light btn-text-primary btn-hover-light-primary mr-3" title="' +
			encodeGridPermissionText(title || "Edit") + '">' +
			'<i class="flaticon-edit"></i>' +
			"</a>";
	}

	window.InsGridPermissions = {
		encodeText: encodeGridPermissionText,
		isSafeRelativeUrl: isSafeRelativeUrl,
		readCapabilities: readGridCapabilities,
		isProtectedGrid: isProtectedGrid,
		renderActions: renderProtectedGridActions,
		handleFailure: handleProtectedGridFailure,
		deleteRow: deleteProtectedGridRow,
		bindMasterRemoteValidation: bindMasterRemoteValidation,
		buildEditLink: buildProtectedEditLink,
		messages: messages
	};
})(window, jQuery);
