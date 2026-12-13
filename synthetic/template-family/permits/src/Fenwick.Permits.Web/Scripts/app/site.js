var fenwick = window.fenwick || {};

$(function () {
    $('input[data-address-lookup]').each(function () {
        var input = $(this);
        input.on('input', function () {
            if (input.val().length < 3) { return; }
            $.getJSON(input.data('address-lookup'), { term: input.val() }, function (matches) {
                input.attr('title', $.map(matches, function (m) { return m.label; }).join('\n'));
            });
        });
    });
});
