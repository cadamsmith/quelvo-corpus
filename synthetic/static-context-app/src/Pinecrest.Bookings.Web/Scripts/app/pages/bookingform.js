// Needs api.js. Plain jQuery: the form is rendered and validated by the server.
pinecrest.pages.bookingForm = (function () {
    var timer;

    function quote() {
        var form = $('#booking-form');
        $.post(pinecrest.api.url('Bookings/Quote'), form.serialize()).done(function (result) {
            $('#quote').text(result.Success ? result.CostText : '-');
            $('#quote-problem').text(result.Success ? '' : result.Message);
        });
    }

    function freeTimes() {
        var roomId = $('#RoomId').val();
        var date = $('#Date').val();
        if (!roomId || !/^\d{2}\/\d{2}\/\d{4}$/.test(date)) {
            $('#free-times').text('');
            return;
        }
        pinecrest.api.get('Bookings/FreeTimes', { roomId: roomId, date: date }).done(function (ranges) {
            var text = $.map(ranges, function (r) { return r.From + ' to ' + r.To; }).join(', ');
            $('#free-times').text(text ? 'Free that day: ' + text : 'Nothing free that day.');
        });
    }

    return {
        init: function () {
            $('#booking-form').on('change keyup', 'input, select', function () {
                window.clearTimeout(timer);
                timer = window.setTimeout(function () { quote(); freeTimes(); }, 400);
            });
            quote();
            freeTimes();
        }
    };
})();
