// Needs models/member.js.
pinecrest.pages.members = (function () {
    function ViewModel(rows, canEdit, canDeactivate) {
        var self = this;
        self.canEdit = canEdit;
        self.canDeactivate = canDeactivate;
        self.members = ko.observableArray($.map(rows, function (r) { return new pinecrest.models.Member(r); }));
        self.filter = ko.observable('');
        self.showInactive = ko.observable(false);
        self.editing = ko.observable(new pinecrest.models.Member({}));

        self.visible = ko.computed(function () {
            var text = self.filter().toLowerCase();
            return ko.utils.arrayFilter(self.members(), function (m) {
                if (!self.showInactive() && !m.IsActive()) { return false; }
                return !text || m.FullName().toLowerCase().indexOf(text) >= 0 || m.Email().toLowerCase().indexOf(text) >= 0;
            });
        });

        self.edit = function (member) {
            self.editing(new pinecrest.models.Member(ko.toJS(member)));
        };

        self.save = function () {
            var m = self.editing();
            pinecrest.api.post('Members/Save', {
                memberId: m.MemberId(), fullName: m.FullName(), email: m.Email(), phone: m.Phone(), membershipType: m.MembershipType()
            }).done(function () { window.location.reload(); });
        };

        self.toggle = function (member) {
            pinecrest.api.post('Members/SetActive', { id: member.MemberId(), active: !member.IsActive() }).done(function () {
                member.IsActive(!member.IsActive());
            });
        };
    }

    return {
        init: function (rows) {
            var element = document.getElementById('members');
            ko.applyBindings(new ViewModel(rows, element.getAttribute('data-can-edit') === 'true', element.getAttribute('data-can-deactivate') === 'true'), element);
        }
    };
})();
