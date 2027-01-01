$(function () {
    const trigger = document.getElementById('kt_quick_user_mobile_toggle');
    const drawer = document.getElementById('kt_quick_user');
    const sidebar = document.getElementById('kt_aside');
    if (!trigger || !drawer || !sidebar || trigger.dataset.profileBound || typeof KTUtil === 'undefined') {
        return;
    }

    // Metronic owns both instances, including their overlays and close handlers.
    const profile = KTUtil.data(drawer).get('offcanvas');
    const aside = KTUtil.data(sidebar).get('offcanvas');
    if (!profile || !aside) {
        return;
    }

    trigger.dataset.profileBound = 'true';
    const mobile = window.matchMedia('(max-width: 991.98px)');
    const closeButton = document.getElementById('kt_quick_user_close');

    trigger.addEventListener('click', function () {
        if (profile.isShown()) {
            profile.hide();
        } else {
            profile.show();
        }
    });

    aside.on('beforeShow', function () {
        profile.hide();
    });
    profile.on('beforeShow', function () {
        aside.hide();
    });
    profile.on('afterShow', function () {
        trigger.setAttribute('aria-expanded', 'true');
        if (mobile.matches && closeButton) {
            closeButton.focus({ preventScroll: true });
        }
    });
    profile.on('afterHide', function () {
        trigger.setAttribute('aria-expanded', 'false');
        if (mobile.matches && (drawer.contains(document.activeElement) || document.activeElement === document.body)) {
            trigger.focus({ preventScroll: true });
        }
    });

    document.addEventListener('keydown', function (event) {
        if (mobile.matches && event.key === 'Escape' && !event.defaultPrevented && profile.isShown()) {
            profile.hide();
        }
    });
    mobile.addEventListener('change', function () {
        aside.hide();
        profile.hide();
    });
});
(function () {
    let $navigationLoaders = $();

    jQuery(window)
        .off('.layoutNavigationLoader')
        .on('beforeunload.layoutNavigationLoader', function () {
            // Leave overlays already shown by other operations under their control.
            const $hidden = $('.loading').not('.show');
            $navigationLoaders = $navigationLoaders.add($hidden);
            $hidden.addClass('show');
        })
        .on('pageshow.layoutNavigationLoader', function (event) {
            if (event.persisted || (event.originalEvent && event.originalEvent.persisted)) {
                $navigationLoaders.removeClass('show');
            }
            $navigationLoaders = $();
        });
})();

jQuery(window).on('load', function () {
    let $parent_div = $('li.menu-item-active').closest('div.menu-submenu');
    $parent_div.show();
    let $most_parent_li = $parent_div.closest('li');
    $most_parent_li.addClass('menu-item-here menu-item-open');
    refreshAsideMenuScroll();
});

jQuery(window).on('resize', function () {
    refreshAsideMenuScroll();
});

/**
 * Recalculates aside menu scroll after the pinned logout footer takes space.
 */
function refreshAsideMenuScroll() {
    if (typeof KTLayoutAsideMenu === 'undefined' || !KTLayoutAsideMenu.getMenu) {
        return;
    }

    const menu = KTLayoutAsideMenu.getMenu();
    if (menu && typeof menu.scrollUpdate === 'function') {
        menu.scrollUpdate();
    }
}
