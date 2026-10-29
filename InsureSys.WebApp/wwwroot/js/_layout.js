/**
 * Keeps the Metronic 8 aside accordion and scroll region aligned with the active route.
 */
(function () {
    "use strict";

    /**
     * Shows the loading indicator while the next document is requested.
     */
    function showPageLoader() {
        var loader = document.querySelector(".loading");
        if (loader) {
            loader.classList.add("show");
        }
    }

    /**
     * Expands the accordion that contains the active menu link.
     */
    function openActiveAccordion() {
        var activeLink = document.querySelector("#kt_aside_menu .menu-link.active");
        if (!activeLink) {
            return;
        }

        var accordion = activeLink.closest(".menu-item.menu-accordion");
        if (accordion) {
            accordion.classList.add("here", "show");
        }
    }

    /**
     * Recalculates the aside scroll area after the pinned logout strip takes space.
     */
    function refreshAsideMenuScroll() {
        if (typeof KTScroll === "undefined" || typeof KTScroll.getInstance !== "function") {
            return;
        }

        var wrapper = document.getElementById("kt_aside_menu_wrapper");
        if (!wrapper) {
            return;
        }

        var scroll = KTScroll.getInstance(wrapper);
        if (scroll && typeof scroll.update === "function") {
            scroll.update();
        }
    }

    /**
     * Applies the active-route menu state and refreshes aside scroll.
     */
    function syncAsideMenuState() {
        openActiveAccordion();
        refreshAsideMenuScroll();
    }

    document.addEventListener("DOMContentLoaded", syncAsideMenuState);
    window.addEventListener("load", syncAsideMenuState);
    window.addEventListener("resize", refreshAsideMenuScroll);
    window.addEventListener("beforeunload", showPageLoader);
})();
