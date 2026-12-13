// Shared helpers for every Marlowe Fleet page. Loaded from the layout after jQuery.
var fleet = fleet || {};

fleet.url = function (path) {
    return fleet.root + path;
};

fleet.message = function (text, ok) {
    $('#fleet-message')
        .removeClass('alert-success alert-danger')
        .addClass(ok ? 'alert-success' : 'alert-danger')
        .text(text)
        .show();
    window.setTimeout(function () { $('#fleet-message').fadeOut(); }, 6000);
};

// POSTs to an action that answers { success: bool, message: string, ... } and calls done only on success.
fleet.post = function (path, data, done) {
    $.ajax({ url: fleet.url(path), type: 'POST', data: data, traditional: true })
        .done(function (result) {
            if (result && result.success === false) {
                fleet.message(result.message || 'That did not work.', false);
                if (result.sent === undefined) { return; }
            }
            if (done) { done(result); }
        })
        .fail(function (xhr) {
            if (xhr.status === 401) {
                window.location.reload();
                return;
            }
            fleet.message('The server reported an error (' + xhr.status + ').', false);
        });
};

// MVC's JSON serializer writes dates as "/Date(1700000000000)/".
fleet.parseDate = function (value) {
    var match = /\/Date\((-?\d+)\)\//.exec(value || '');
    return match ? new Date(parseInt(match[1], 10)) : null;
};

fleet.formatDate = function (date) {
    if (!date) { return ''; }
    function two(n) { return n < 10 ? '0' + n : '' + n; }
    return two(date.getDate()) + '/' + two(date.getMonth() + 1) + '/' + date.getFullYear();
};

fleet.fillSelect = function (select, options, placeholder) {
    select.empty();
    if (placeholder !== undefined) {
        select.append($('<option>').val('').text(placeholder));
    }
    $.each(options, function (i, option) {
        select.append($('<option>').val(option.id).text(option.text));
    });
};
