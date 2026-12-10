mergeInto(LibraryManager.library, {
    DisableContextMenu: function () {
        document.addEventListener("contextmenu", function (e) {
            e.preventDefault();
        }, true);

        var longPressTimer = null;

        document.addEventListener("touchstart", function (e) {
            longPressTimer = setTimeout(function () {
                e.preventDefault();
            }, 500);
        }, { passive: false });

        document.addEventListener("touchend", function () {
            clearTimeout(longPressTimer);
        });

        document.addEventListener("touchmove", function () {
            clearTimeout(longPressTimer);
        });

        document.addEventListener("selectstart", function (e) {
            e.preventDefault();
        }, true);
    }
});