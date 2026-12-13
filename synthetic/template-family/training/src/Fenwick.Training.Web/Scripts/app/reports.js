// Depends on site.js.
fenwick.reports = (function ($) {
    $(function () {
        $('table.table tr').filter(function () { return $(this).find('td:last').text() < 7; }).addClass('warning');
    });
    return {};
})(jQuery);
