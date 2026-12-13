// Needs namespace.js.
pinecrest.util = (function () {
    function two(n) { return n < 10 ? '0' + n : '' + n; }

    // The server sends dates two ways: Json.NET writes "2030-03-06T10:00:00", and the older
    // serializers write "/Date(1899021600000)/". Both arrive here.
    function parseDate(value) {
        if (!value) { return null; }
        var legacy = /\/Date\((-?\d+)\)\//.exec(value);
        if (legacy) { return new Date(parseInt(legacy[1], 10)); }
        var iso = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2}):(\d{2})/.exec(value);
        if (iso) { return new Date(+iso[1], +iso[2] - 1, +iso[3], +iso[4], +iso[5], +iso[6]); }
        return null;
    }

    function time(date) { return date ? two(date.getHours()) + ':' + two(date.getMinutes()) : ''; }
    function day(date) { return date ? two(date.getDate()) + '/' + two(date.getMonth() + 1) + '/' + date.getFullYear() : ''; }
    function isoDay(date) { return date.getFullYear() + '-' + two(date.getMonth() + 1) + '-' + two(date.getDate()); }
    function money(amount) { return (Math.round(amount * 100) / 100).toFixed(2); }

    function message(text, ok) {
        $('#page-message').removeClass('flash-success flash-error').addClass(ok ? 'flash-success' : 'flash-error').text(text).show();
    }

    return { parseDate: parseDate, time: time, day: day, isoDay: isoDay, money: money, message: message };
})();
