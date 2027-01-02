(function ($) {
	"use strict";

	function selectedPermissionCount() {
		return $(".js-permission-checkbox:checked").length;
	}

	function updateSelectedPermissionCount() {
		var total = Number.parseInt($("#permissionTotalCount").text(), 10) || 0;
		$("#permissionSelectedCount").text(selectedPermissionCount() + " of " + total);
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

	function bindPermissionPreview() {
		$(document)
			.off("change.rolePermissions")
			.on("change.rolePermissions", ".js-permission-checkbox", function () {
				updateSelectedPermissionCount();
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
			});
	}

	function initPermissionTooltips() {
		if (typeof $.fn.tooltip === "function")
			$('#permissionMatrix [data-toggle="tooltip"]').tooltip();
	}

	$(function () {
		if (!$("#permissionMatrix").length)
			return;

		bindPermissionPreview();
		initPermissionTooltips();
		updateSelectedPermissionCount();
	});
})(jQuery);
