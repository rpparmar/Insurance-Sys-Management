/**
 * Copies Bootstrap 4 data-api attributes onto the Bootstrap 5 names
 * so existing views keep opening modals, dropdowns, and collapses.
 */
(function () {
    "use strict";

    /**
     * Mirrors data-toggle, data-target, and data-dismiss when the Bootstrap 5 attribute is absent.
     * @param {Element} element
     */
    function mirrorBootstrapDataApi(element) {
        if (!element || element.nodeType !== 1) {
            return;
        }

        var toggle = element.getAttribute("data-toggle");
        if (toggle && !element.hasAttribute("data-bs-toggle")) {
            element.setAttribute("data-bs-toggle", toggle);
        }

        var target = element.getAttribute("data-target");
        if (target && !element.hasAttribute("data-bs-target")) {
            element.setAttribute("data-bs-target", target);
        }

        var dismiss = element.getAttribute("data-dismiss");
        if (dismiss && !element.hasAttribute("data-bs-dismiss")) {
            element.setAttribute("data-bs-dismiss", dismiss);
        }

        var parent = element.getAttribute("data-parent");
        if (parent && !element.hasAttribute("data-bs-parent")) {
            element.setAttribute("data-bs-parent", parent);
        }
    }

    /**
     * Mirrors data-api attributes on the current document.
     */
    function mirrorExistingMarkup() {
        var nodes = document.querySelectorAll("[data-toggle], [data-target], [data-dismiss], [data-parent]");
        for (var i = 0; i < nodes.length; i++) {
            mirrorBootstrapDataApi(nodes[i]);
        }
    }

    document.addEventListener("click", function (event) {
        var trigger = event.target && event.target.closest
            ? event.target.closest("[data-toggle], [data-dismiss], [data-target], [data-parent]")
            : null;
        if (trigger) {
            mirrorBootstrapDataApi(trigger);
        }
    }, true);

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", mirrorExistingMarkup);
    } else {
        mirrorExistingMarkup();
    }
})();
