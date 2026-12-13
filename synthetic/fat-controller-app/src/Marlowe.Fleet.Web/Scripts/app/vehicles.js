// Vehicles list and vehicle details pages.
fleet.vehicles = (function () {
    function initList() {
        var table = $('#vehicles').DataTable({
            paging: false,
            searching: false,
            ajax: {
                url: fleet.url('Vehicles/List'),
                data: function () {
                    var f = {};
                    $.each($('#vehicle-filters').serializeArray(), function (i, pair) { f[pair.name] = pair.value; });
                    return f;
                }
            },
            columns: [
                { data: 'FleetNumber' }, { data: 'Registration' }, { data: 'Description' }, { data: 'VehicleType' }, { data: 'Depot' },
                { data: 'OdometerKm', className: 'text-right', render: function (km) { return km.toLocaleString() + ' km'; } },
                { data: 'Status' }, { data: 'OpenWorkOrders' },
                { data: 'NextInspection', render: function (text, type, row) { return row.InspectionOverdue ? '<span class="text-danger">' + text + ' overdue</span>' : text; } }
            ],
            createdRow: function (row, data) { $(row).data('id', data.VehicleId); }
        });

        $('#vehicle-filters').on('change keyup', 'select, input', function () { table.ajax.reload(); });
        $('#vehicles tbody').on('click', 'tr', function () {
            window.location = fleet.url('Vehicles/Details/' + $(this).data('id'));
        });
        $('#new-vehicle').on('click', function () { $('#vehicle-dialog').modal('show'); });
        $('#vehicle-save').on('click', function () {
            fleet.post('Vehicles/Create', $('#vehicle-form').serialize(), function (result) {
                window.location = fleet.url('Vehicles/Details/' + result.id);
            });
        });
    }

    function initDetails(id, canManage) {
        function loadInspections() {
            $.getJSON(fleet.url('Vehicles/Inspections'), { id: id }, function (result) {
                var body = $('#inspections tbody').empty();
                $.each(result.data, function (i, inspection) {
                    var actions = $('<td>');
                    if (!inspection.CompletedOn) {
                        $.each(['Pass', 'Advisory', 'Fail'], function (j, outcome) {
                            $('<button type="button" class="btn btn-xs btn-default">').text(outcome).on('click', function () {
                                var inspector = window.prompt('Inspector name?');
                                if (!inspector) { return; }
                                fleet.post('Vehicles/CompleteInspection', { id: inspection.InspectionId, result: outcome, inspectorName: inspector }, function (r) {
                                    if (r.workOrderId) { fleet.message('The vehicle is off the road and an urgent work order was raised.', false); }
                                    window.location.reload();
                                });
                            }).appendTo(actions);
                        });
                        if (canManage) {
                            $('<button type="button" class="btn btn-xs btn-link">').text('Delete').on('click', function () {
                                fleet.post('Vehicles/DeleteInspection', { id: inspection.InspectionId }, loadInspections);
                            }).appendTo(actions);
                        }
                    }
                    $('<tr>').toggleClass('danger', inspection.IsOverdue)
                        .append($('<td>').text(inspection.InspectionType), $('<td>').text(inspection.DueOn), $('<td>').text(inspection.CompletedOn))
                        .append($('<td>').text(inspection.Result || ''), $('<td>').text(inspection.InspectorName || ''), actions)
                        .appendTo(body);
                });
            });
        }

        $.getJSON(fleet.url('WorkOrders/ByVehicle'), { vehicleId: id }, function (result) {
            var body = $('#vehicle-work-orders tbody').empty();
            $.each(result.data, function (i, order) {
                $('<tr>').append($('<td>').text(order.Reference), $('<td>').text(order.Title), $('<td>').text(order.Status),
                    $('<td>').text(order.OpenedOn), $('<td>').text(order.ClosedOn), $('<td class="text-right">').text(order.TotalCost)).appendTo(body);
            });
        });
        $.getJSON(fleet.url('Vehicles/CostSummary'), { id: id }, function (result) { $('#vehicle-cost').text(result.total); });
        loadInspections();

        $('#update-odometer').on('click', function () {
            fleet.post('Vehicles/UpdateOdometer', { id: id, odometerKm: $('#new-odometer').val() }, function () { window.location.reload(); });
        });
        $('#toggle-off-road').on('click', function () {
            var offRoad = $(this).data('off-road') !== true;
            var reason = window.prompt(offRoad ? 'Why is it off the road?' : 'Note for returning to service?') || '';
            fleet.post('Vehicles/SetOffRoad', { id: id, offRoad: offRoad, reason: reason }, function () { window.location.reload(); });
        });
        $('#retire-vehicle').on('click', function () {
            var notes = window.prompt('Retire this vehicle? Add a note:');
            if (notes === null) { return; }
            fleet.post('Vehicles/Retire', { id: id, notes: notes }, function () { window.location.reload(); });
        });
        $('#add-inspection').on('click', function () {
            fleet.post('Vehicles/AddInspection', { vehicleId: id, inspectionType: $('#inspection-type').val(), dueOn: $('#inspection-due').val() }, loadInspections);
        });
    }

    return { initList: initList, initDetails: initDetails };
})();
