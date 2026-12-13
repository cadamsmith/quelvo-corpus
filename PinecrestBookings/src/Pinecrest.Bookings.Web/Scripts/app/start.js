// Loaded last. Things every page needs once the rest of the bundle is in place.
$(function () {
    $(document).ajaxError(function (event, xhr) {
        if (xhr.status === 401) { window.location.reload(); }
    });
    window.setTimeout(function () { $('.flash').not('#page-message').fadeOut(); }, 8000);
});
