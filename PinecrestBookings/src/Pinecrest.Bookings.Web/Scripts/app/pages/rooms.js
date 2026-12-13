// Needs api.js. Room data arrives camelCased from Json.NET.
pinecrest.pages.rooms = (function () {
    function blank() {
        return { roomId: 0, name: '', capacity: '', hourlyRate: '', hasProjector: false };
    }

    function ViewModel(canManage) {
        var self = this;
        self.canManage = canManage;
        self.rooms = ko.observableArray([]);
        self.includeInactive = ko.observable(false);
        self.editing = ko.observable(blank());

        self.load = function () {
            pinecrest.api.get('Rooms/List', { includeInactive: self.includeInactive() }).done(self.rooms);
        };
        self.includeInactive.subscribe(self.load);

        self.edit = function (room) { self.editing($.extend({}, room)); };

        self.save = function () {
            pinecrest.api.post('Rooms/Save', self.editing()).done(function () {
                self.editing(blank());
                self.load();
            });
        };

        self.toggle = function (room) {
            pinecrest.api.post('Rooms/SetActive', { id: room.roomId, active: !room.isActive }).done(self.load);
        };

        self.load();
    }

    return {
        init: function () {
            var element = document.getElementById('rooms');
            ko.applyBindings(new ViewModel(element.getAttribute('data-can-manage') === 'true'), element);
        }
    };
})();
