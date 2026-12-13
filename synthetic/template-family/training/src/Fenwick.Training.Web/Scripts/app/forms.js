// Depends on site.js.
fenwick.forms = (function ($) {
    $(function () {
        $('form').on('submit', function () { $(this).find(':submit').prop('disabled', true); });
    });
    return {};
})(jQuery);
