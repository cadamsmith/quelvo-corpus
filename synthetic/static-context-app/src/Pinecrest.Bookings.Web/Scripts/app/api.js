// Needs namespace.js and util.js.
pinecrest.api = (function () {
    function url(path) { return pinecrest.root + path; }

    function token() {
        return $('input[name=__RequestVerificationToken]').first().val();
    }

    function get(path, data) {
        return $.getJSON(url(path), data);
    }

    // Posts a form-encoded body with the anti-forgery token. Answers come back in two shapes:
    // { Success, Message } from the older actions and { success, message } from the Json.NET ones.
    function post(path, data) {
        var body = $.extend({}, data, { __RequestVerificationToken: token() });
        return $.ajax({ url: url(path), type: 'POST', data: body }).then(function (result) {
            var ok = result.Success !== undefined ? result.Success : result.success;
            var text = result.Message !== undefined ? result.Message : result.message;
            if (ok === false) {
                pinecrest.util.message(text || 'That did not work.', false);
                return $.Deferred().reject(result).promise();
            }
            return result;
        }, function (xhr) {
            pinecrest.util.message(xhr.status === 403 ? 'You do not have permission to do that.' : 'The server reported an error (' + xhr.status + ').', false);
        });
    }

    return { url: url, get: get, post: post };
})();
