$(function () {});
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
