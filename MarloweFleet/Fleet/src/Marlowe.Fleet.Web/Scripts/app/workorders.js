// Work orders page: the list, the dialog, and every button in it.
(function () {
    var table;
    var canManage = $('#work-orders').data('can-manage') === true;
    var dialog = $('#work-order-dialog');
    var form = $('#work-order-form');

    function filters() {
        var f = {};
        $.each($('#work-order-filters').serializeArray(), function (i, pair) { f[pair.name] = pair.value; });
        return f;
    }

    function reload() {
        table.ajax.reload(null, false);
    }

    function selectedIds() {
        return $('#work-orders tbody input:checked').map(function () { return $(this).val(); }).get();
    }

    function loadLines(id) {
        $.getJSON(fleet.url('WorkOrders/Lines'), { id: id }, function (result) {
            var body = $('#wo-lines tbody').empty();
            $.each(result.data, function (i, line) {
                var remove = $('<button type="button" class="btn btn-xs btn-default">').text('Remove').on('click', function () {
                    fleet.post('WorkOrders/RemoveLine', { lineId: line.WorkOrderLineId }, function () { open(id); reload(); });
                });
                $('<tr>')
                    .append($('<td>').text(line.PartNumber), $('<td>').text(line.Description), $('<td>').text(line.Quantity))
                    .append($('<td class="text-right">').text(line.UnitCost), $('<td class="text-right">').text(line.LineCost))
                    .append($('<td>').text(line.AddedOn + ' ' + line.AddedBy), $('<td>').append(remove))
                    .appendTo(body);
            });
        });
        $.getJSON(fleet.url('WorkOrders/History'), { id: id }, function (result) {
            var list = $('#wo-history').empty();
            $.each(result.data, function (i, entry) {
                $('<li>').text(entry.OccurredOn + '  ' + entry.UserName + '  ' + entry.Action + (entry.Detail ? ': ' + entry.Detail : '')).appendTo(list);
            });
        });
    }

    function open(id) {
        form[0].reset();
        form.find('[name=WorkOrderId]').val(id);
        $('#wo-lines-panel, #wo-actions').toggle(id !== 0);
        $('#wo-reference, #wo-opened').text('');

        $.when(
            $.getJSON(fleet.url('WorkOrders/VehicleOptions')),
            $.getJSON(fleet.url('WorkOrders/TechnicianOptions')),
            $.getJSON(fleet.url('WorkOrders/PriorityOptions'))
        ).done(function (vehicles, technicians, priorities) {
            fleet.fillSelect(form.find('[name=VehicleId]'), vehicles[0]);
            fleet.fillSelect(form.find('[name=TechnicianId]'), technicians[0], 'Unassigned');
            fleet.fillSelect(form.find('[name=Priority]'), $.map(priorities[0], function (p) { return { id: p, text: p }; }));
            form.find('[name=Priority]').val('Normal');
            form.find('[name=TechnicianId]').prop('disabled', !canManage);

            if (id === 0) {
                dialog.modal('show');
                return;
            }

            $.getJSON(fleet.url('WorkOrders/Get'), { id: id }, function (result) {
                if (!result.success) { fleet.message(result.message, false); return; }
                var order = result.data;
                $.each(['VehicleId', 'TechnicianId', 'Title', 'Description', 'Priority', 'DueOn', 'OdometerKm', 'LabourHours'], function (i, name) {
                    form.find('[name=' + name + ']').val(order[name] === null ? '' : order[name]);
                });
                $('#wo-reference').text(order.Reference + ' (' + order.Status + ')');
                $('#wo-opened').text('Opened ' + fleet.formatDate(fleet.parseDate(order.OpenedOn)) + ' by ' + order.OpenedBy
                    + (order.ClosedOn ? ', closed ' + order.ClosedOn + ' by ' + order.ClosedBy : ''));
                $('#wo-save, #wo-add-line').toggle(order.CanEdit);
                $('#wo-actions [data-action=Start]').toggle(order.Status === 'Open' || order.Status === 'OnHold');
                $('#wo-actions [data-action=Hold]').toggle(order.Status === 'Open' || order.Status === 'InProgress');
                $('#wo-actions [data-action=Close]').toggle(order.CanClose);
                $('#wo-actions [data-action=Reopen]').toggle(canManage && order.Status === 'Closed');
                $('#wo-actions [data-action=Delete]').toggle(canManage);
                loadLines(id);
                dialog.modal('show');
            });
        });
    }

    $(function () {
        $.getJSON(fleet.url('WorkOrders/PriorityOptions'), function (priorities) {
            $.each(priorities, function (i, p) { $('#filter-priority').append($('<option>').text(p)); });
        });
        if (canManage) {
            $.getJSON(fleet.url('WorkOrders/TechnicianOptions'), function (options) {
                $.each(options, function (i, o) { $('#bulk-technician').append($('<option>').val(o.id).text(o.text)); });
            });
        }
        $.getJSON(fleet.url('WorkOrders/PartOptions'), function (options) {
            fleet.fillSelect($('#wo-part'), options);
        });

        table = $('#work-orders').DataTable({
            serverSide: true,
            searching: false,
            ordering: false,
            pageLength: 25,
            ajax: {
                url: fleet.url('WorkOrders/List'),
                data: function (d) { return $.extend({ draw: d.draw, start: d.start, length: d.length }, filters()); }
            },
            columns: [
                { data: 'WorkOrderId', render: function (id) { return canManage ? '<input type="checkbox" value="' + id + '" />' : ''; } },
                { data: 'Reference' }, { data: 'Title' }, { data: 'Vehicle' }, { data: 'Depot' }, { data: 'Technician' },
                { data: 'Priority' }, { data: 'Status' }, { data: 'OpenedOn' }, { data: 'DueOn' },
                { data: 'TotalCost', className: 'text-right' }
            ],
            createdRow: function (row, data) {
                $(row).toggleClass('fleet-overdue', data.IsOverdue).data('id', data.WorkOrderId);
            }
        });

        $('#work-order-filters').on('change keyup', 'select, input', reload);
        $('#work-orders tbody').on('click', 'tr', function (e) {
            if ($(e.target).is('input')) { return; }
            open($(this).data('id'));
        });
        $('#new-work-order').on('click', function () { open(0); });

        $('#wo-save').on('click', function () {
            var id = parseInt(form.find('[name=WorkOrderId]').val(), 10);
            var disabled = form.find(':disabled').prop('disabled', false);
            var data = form.serialize();
            disabled.prop('disabled', true);
            fleet.post(id === 0 ? 'WorkOrders/Create' : 'WorkOrders/Update', data, function (result) {
                dialog.modal('hide');
                reload();
                if (result.reference) { fleet.message('Created ' + result.reference + '.', true); }
            });
        });

        $('#wo-add-line-button').on('click', function () {
            var id = parseInt(form.find('[name=WorkOrderId]').val(), 10);
            fleet.post('WorkOrders/AddLine', { workOrderId: id, partId: $('#wo-part').val(), quantity: $('#wo-quantity').val() }, function (result) {
                if (result.belowReorder) { fleet.message('That part is now below its reorder level (' + result.remaining + ' left).', false); }
                loadLines(id);
                reload();
            });
        });

        $('#wo-actions').on('click', 'button', function () {
            var action = $(this).data('action');
            var id = parseInt(form.find('[name=WorkOrderId]').val(), 10);
            var data = { id: id };
            if (action === 'Hold' || action === 'Reopen') {
                data.reason = window.prompt('Reason?');
                if (!data.reason) { return; }
            }
            if (action === 'Close') {
                data.labourHours = form.find('[name=LabourHours]').val();
                data.odometerKm = form.find('[name=OdometerKm]').val();
            }
            if (action === 'Delete' && !window.confirm('Delete this work order and return its parts to stock?')) { return; }
            fleet.post('WorkOrders/' + action, data, function (result) {
                dialog.modal('hide');
                reload();
                if (result.totalCost) { fleet.message('Closed. Total cost ' + result.totalCost + '.', true); }
            });
        });

        $('#bulk-assign').on('click', function () {
            fleet.post('WorkOrders/BulkAssign', { ids: selectedIds(), technicianId: $('#bulk-technician').val() }, function (result) {
                fleet.message(result.changed + ' work orders assigned.', true);
                reload();
            });
        });
        $('#bulk-close').on('click', function () {
            fleet.post('WorkOrders/BulkClose', { ids: selectedIds() }, function (result) {
                fleet.message(result.closed + ' closed' + (result.skipped.length ? ', skipped ' + result.skipped.join(', ') : '') + '.', true);
                reload();
            });
        });
    });
})();
