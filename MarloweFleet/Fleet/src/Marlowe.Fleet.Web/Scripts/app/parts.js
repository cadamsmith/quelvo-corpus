// Parts page: stock list, adjustments and the usage table.
$(function () {
    var canAdjust = $('#parts').data('can-adjust') === true;
    var months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

    var table = $('#parts').DataTable({
        paging: false,
        ajax: {
            url: fleet.url('Parts/List'),
            data: function () { return { includeInactive: $('#include-inactive').is(':checked') }; }
        },
        columns: [
            { data: 'PartNumber' }, { data: 'Description' },
            { data: 'UnitCost', className: 'text-right', render: function (cost) { return cost.toFixed(2); } },
            { data: 'QuantityOnHand', className: 'text-right' }, { data: 'ReorderLevel', className: 'text-right' },
            { data: 'PartId', orderable: false, render: function (id) { return canAdjust ? '<button type="button" class="btn btn-xs btn-default adjust" data-id="' + id + '">Adjust stock</button>' : ''; } }
        ],
        createdRow: function (row, data) {
            $(row).toggleClass('danger', data.IsActive && data.QuantityOnHand < data.ReorderLevel).toggleClass('text-muted', !data.IsActive);
        }
    });

    $('#include-inactive').on('change', function () { table.ajax.reload(); });

    $('#parts tbody').on('click', 'button.adjust', function () {
        var change = parseInt(window.prompt('Change in quantity (use a minus sign to remove stock):'), 10);
        if (!change) { return; }
        var reason = window.prompt('Reason?');
        if (!reason) { return; }
        fleet.post('Parts/AdjustStock', { id: $(this).data('id'), change: change, reason: reason }, function () { table.ajax.reload(); });
    });

    $('#new-part').on('click', function () {
        var number = window.prompt('Part number?');
        var description = number && window.prompt('Description?');
        var cost = description && window.prompt('Unit cost?');
        if (!cost) { return; }
        fleet.post('Parts/Save', { partId: 0, partNumber: number, description: description, unitCost: cost, reorderLevel: 0 }, function () { table.ajax.reload(); });
    });

    $.getJSON(fleet.url('Parts/Usage'), function (result) {
        var body = $('#part-usage tbody').empty();
        $.each(result.data, function (i, row) {
            $('<tr>').append($('<td>').text(months[row.UsageMonth - 1]), $('<td>').text(row.PartNumber), $('<td>').text(row.Description),
                $('<td class="text-right">').text(row.QuantityUsed), $('<td class="text-right">').text(row.TotalCost.toFixed(2))).appendTo(body);
        });
    });
});
