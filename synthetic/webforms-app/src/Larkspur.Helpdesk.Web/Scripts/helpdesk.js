// Larkspur Helpdesk page script. Registered with the ScriptManager in the master page,
// so it loads after the Microsoft Ajax library (Sys.*).
var helpdesk = helpdesk || {};

// Shows subject suggestions under the search box, using the TicketLookup web service proxy.
helpdesk.wireSubjectSuggestions = function (textBoxId, targetId) {
    var box = document.getElementById(textBoxId);
    var target = document.getElementById(targetId);
    if (!box || !target || box.getAttribute('data-wired')) { return; }
    box.setAttribute('data-wired', 'true');

    var timer = null;
    box.onkeyup = function () {
        window.clearTimeout(timer);
        timer = window.setTimeout(function () {
            Larkspur.Helpdesk.Web.Services.TicketLookup.SearchSubjects(box.value, function (subjects) {
                target.innerHTML = '';
                for (var i = 0; i < subjects.length; i++) {
                    var link = document.createElement('a');
                    link.href = '#';
                    link.appendChild(document.createTextNode(subjects[i]));
                    link.onclick = (function (text) {
                        return function () { box.value = text; target.innerHTML = ''; return false; };
                    })(subjects[i]);
                    target.appendChild(link);
                }
            });
        }, 300);
    };
};

if (typeof Sys !== 'undefined') { Sys.Application.notifyScriptLoaded(); }
