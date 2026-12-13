var fenwick = window.fenwick || {};

fenwick.site = (function ($) {
    function confirmLinks() {
        $('a[data-confirm]').on('click', function (e) {
            if (!window.confirm($(this).data('confirm'))) { e.preventDefault(); }
        });
    }

    return { start: function () { confirmLinks(); } };
})(jQuery);

$(function () { fenwick.site.start(); });
