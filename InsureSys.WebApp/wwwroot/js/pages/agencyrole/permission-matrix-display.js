(function ($, window) {
	"use strict";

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

	function setAllAdvanced(isExpanded, isModuleVisible) {
		$(".js-permission-advanced").each(function () {
			var $button = $(this);
			if (typeof isModuleVisible === "function" && !isModuleVisible($button.attr("data-module-key")))
				return;
			setAdvancedExpanded($button, isExpanded);
		});
	}

	window.PermissionMatrixDisplay = {
		setAdvancedExpanded: setAdvancedExpanded,
		setAllAdvanced: setAllAdvanced
	};
})(jQuery, window);
