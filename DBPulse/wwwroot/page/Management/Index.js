/* Management/Index sayfasına özel script */
(function ($) {
    'use strict';

    var PAGE_SIZE = 20;
    var UNEXPECTED_ERROR = 'Beklenmedik bir hata oluştu. Lütfen daha sonra tekrar deneyin.';
    var STATUS_TEXT = { Y: 'Aktif', N: 'Pasif' };
    var MAX_SHORT = 32767; // Port ve timeout alanları short tipindedir

    var $database = $('#databaseSelect');
    var $status = $('#statusSelect');
    var $alert = $('#filterAlert');
    var $resultPanel = $('#resultPanel');

    var $modal = $('#databaseModal');
    var modal = new bootstrap.Modal($modal[0]);
    var $form = $('#databaseForm');
    var $modalAlert = $('#modalAlert');
    var $saveButton = $('#saveButton');
    var $serviceName = $('#dbServiceName');
    var mode = 'update'; // 'update' | 'add'
    var lastRequest = null; // Son listeleme kriterleri (kayıt sonrası tabloyu tazelemek için)

    var DT_LANGUAGE = {
        emptyTable: 'Kayıt bulunamadı',
        thousands: '.',
        decimal: ',',
        zeroRecords: 'Eşleşen kayıt bulunamadı',
        info: '_TOTAL_ kayıttan _START_ - _END_ arası gösteriliyor',
        infoEmpty: 'Kayıt yok',
        infoFiltered: '(_MAX_ kayıt içinden filtrelendi)',
        search: 'Ara:',
        searchPlaceholder: 'Tabloda ara…',
        paginate: { first: '«', last: '»', next: '›', previous: '‹' },
        aria: { orderable: 'Sıralamak için tıklayın', orderableReverse: 'Ters sıralamak için tıklayın' }
    };

    /* ---------- Yardımcılar ---------- */
    function showAlert($target, message, type) {
        $target.removeClass('filter-alert--warning filter-alert--error')
            .addClass('filter-alert--' + (type || 'warning'))
            .text(message)
            .prop('hidden', false);
    }

    function hideAlert($target) { $target.prop('hidden', true).text(''); }

    function escapeHtml(value) {
        return String(value == null ? '' : value)
            .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;').replace(/'/g, '&#39;');
    }

    function errorFromXhr(xhr) {
        var json = xhr && xhr.responseJSON;
        return (json && (json.errorMessage || json.returnMessage)) || UNEXPECTED_ERROR;
    }

    /** "dd.MM.yyyy HH:mm" -> sıralanabilir "yyyyMMddHHmm" (boş tarih en eskiye) */
    function sortableDate(text) {
        var m = /^(\d{2})\.(\d{2})\.(\d{4})\s+(\d{2}):(\d{2})/.exec(text || '');
        return m ? m[3] + m[2] + m[1] + m[4] + m[5] : '000000000000';
    }

    function statusTag(value) {
        var key = String(value || '').toUpperCase();
        var cls = key === 'Y' ? 'status-tag--on' : 'status-tag--off';
        return '<span class="status-tag ' + cls + '">' + escapeHtml(STATUS_TEXT[key] || key || '-') + '</span>';
    }

    function formatDateTime(value) {
        if (!value) { return ''; }
        var d = new Date(value);
        return isNaN(d.getTime()) ? '' : d.toLocaleDateString('tr-TR') + ' ' + d.toLocaleTimeString('tr-TR', { hour: '2-digit', minute: '2-digit' });
    }

    /* ---------- Grid (DataTables, sayfa başına en fazla 20 kayıt) ---------- */
    var table = new DataTable('#databaseTable', {
        data: [],
        pageLength: PAGE_SIZE,
        lengthChange: false,
        order: [[2, 'asc']],
        language: DT_LANGUAGE,
        columns: [
            { data: 'hostName', render: function (d, type) { return type === 'display' ? '<span class="host-cell">' + escapeHtml(d) + '</span>' : d; } },
            { data: 'port', className: 'num', render: function (d, type) { return type === 'display' ? escapeHtml(d) : d; } },
            { data: 'serviceName', render: function (d, type) { return type === 'display' ? '<strong>' + escapeHtml(d) + '</strong>' : d; } },
            {
                data: 'isEnabled', render: function (d, type) {
                    if (type === 'display') { return statusTag(d); }
                    return STATUS_TEXT[String(d || '').toUpperCase()] || d;
                }
            },
            {
                data: 'lastAnalyzed', type: 'string', render: function (d, type) {
                    if (type === 'sort' || type === 'type') { return sortableDate(d); }
                    if (type === 'display' && !d) { return '<span class="never-analyzed">Henüz analiz edilmedi</span>'; }
                    return escapeHtml(d);
                }
            },
            {
                data: null, orderable: false, searchable: false, className: 'text-end',
                render: function () {
                    return '<button type="button" class="btn-detail" title="Detayı görüntüle / güncelle">' +
                        '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/></svg>Detay</button>';
                }
            }
        ]
    });

    function renderResults(rows, context) {
        table.clear().rows.add(rows).draw();
        $('#resultCount').text(rows.length + ' kayıt');
        $('#resultContext').empty().append(
            $('<span class="crumb">').text('Database: ' + context.database),
            $('<span class="crumb">').text('Durum: ' + context.status)
        );
        $resultPanel.prop('hidden', false);
        table.columns.adjust();
    }

    function loadDatabases(request, context) {
        lastRequest = { request: request, context: context };
        return $.ajax({ url: '/Management/GetDatabases', type: 'GET', dataType: 'json', data: request })
            .done(function (rows) { renderResults(rows || [], context); })
            .fail(function (xhr) {
                $resultPanel.prop('hidden', true);
                showAlert($alert, errorFromXhr(xhr), 'error');
            });
    }

    /* ---------- Listele ---------- */
    $('#managementForm').on('submit', function (e) {
        e.preventDefault();
        hideAlert($alert);
        loadDatabases(
            { database: $database.val() || '', status: $status.val() || '' },
            { database: $database.find('option:selected').text(), status: $status.find('option:selected').text() }
        );
    });

    $database.add($status).on('change', function () { hideAlert($alert); });

    /* ---------- Modal (detay / güncelleme ve yeni kayıt) ---------- */
    var fields = {
        id: $('#dbId'),
        serviceName: $serviceName,
        hostName: $('#dbHostName'),
        port: $('#dbPort'),
        ocpPathU: $('#dbOcpPathU'),
        ocpPathP: $('#dbOcpPathP'),
        connectionTimeoutSec: $('#dbConnectionTimeout'),
        commandTimeoutSec: $('#dbCommandTimeout'),
        isEnabled: $('#dbIsEnabled')
    };

    function resetFormState() {
        $form.find('.is-invalid').removeClass('is-invalid');
        hideAlert($modalAlert);
        $saveButton.prop('disabled', false);
    }

    function openModal(newMode, row) {
        mode = newMode;
        resetFormState();
        $form[0].reset();
        $form.find('label[for="dbServiceName"] .lock-tag').remove();

        if (mode === 'add') {
            $('#databaseModalEyebrow').text('Yeni Kayıt');
            $('#databaseModalTitle').text('Yeni Veritabanı');
            $('#modalMeta').text('Tüm alanlar zorunludur.');
            $saveButton.text('Kaydet');
            $serviceName.prop('readonly', false).attr('tabindex', null);
            fields.id.val('');
        } else {
            $('#databaseModalEyebrow').text('Veritabanı Detayı');
            $('#databaseModalTitle').text(row.serviceName);
            $('#modalMeta').text(row.createdAt ? 'Oluşturulma: ' + formatDateTime(row.createdAt) : '');
            $saveButton.text('Güncelle');
            // Service Name güncellenemez
            $serviceName.prop('readonly', true).attr('tabindex', '-1');
            $form.find('label[for="dbServiceName"]').append($('<span class="lock-tag">').text('(değiştirilemez)'));

            $.each(fields, function (key, $field) {
                var value = row[key];
                $field.val(value == null ? '' : (key === 'isEnabled' ? String(value).toUpperCase() : value));
            });
        }

        modal.show();
    }

    $modal.on('shown.bs.modal', function () {
        (mode === 'add' ? $serviceName : fields.hostName).trigger('focus');
    });

    $('#newDatabaseButton').on('click', function () { openModal('add'); });

    $('#databaseTable tbody').on('click', '.btn-detail', function () {
        var row = table.row($(this).closest('tr')).data();
        if (row) { openModal('update', row); }
    });

    function isPositiveShort(value) {
        if (!/^\d+$/.test($.trim(value))) { return false; }
        var n = Number(value);
        return n >= 1 && n <= MAX_SHORT;
    }

    function validateForm() {
        var invalid = [];
        var textFields = [fields.hostName, fields.ocpPathU, fields.ocpPathP];
        if (mode === 'add') { textFields.unshift(fields.serviceName); }

        $.each(textFields, function (_, $f) { if (!$.trim($f.val())) { invalid.push($f); } });
        $.each([fields.port, fields.connectionTimeoutSec, fields.commandTimeoutSec], function (_, $f) {
            if (!isPositiveShort($f.val())) { invalid.push($f); }
        });
        if (!fields.isEnabled.val()) { invalid.push(fields.isEnabled); }

        $form.find('.is-invalid').removeClass('is-invalid');
        $.each(invalid, function (_, $f) { $f.addClass('is-invalid'); });
        if (invalid.length) { invalid[0].trigger('focus'); }
        return invalid.length === 0;
    }

    $form.on('input change', '.is-invalid', function () { $(this).removeClass('is-invalid'); });

    $form.on('submit', function (e) {
        e.preventDefault();
        hideAlert($modalAlert);
        if (!validateForm()) {
            showAlert($modalAlert, 'Lütfen işaretli alanları kontrol edin.', 'warning');
            return;
        }

        var payload = {
            Id: fields.id.val(),
            ServiceName: $.trim(fields.serviceName.val()),
            HostName: $.trim(fields.hostName.val()),
            Port: $.trim(fields.port.val()),
            OcpPathU: $.trim(fields.ocpPathU.val()),
            OcpPathP: $.trim(fields.ocpPathP.val()),
            ConnectionTimeoutSec: $.trim(fields.connectionTimeoutSec.val()),
            CommandTimeoutSec: $.trim(fields.commandTimeoutSec.val()),
            IsEnabled: fields.isEnabled.val(),
            __RequestVerificationToken: $('input[name="__RequestVerificationToken"]').first().val()
        };
        var isAdd = mode === 'add';

        $saveButton.prop('disabled', true);
        $.ajax({ url: isAdd ? '/Management/AddDatabase' : '/Management/UpdateDatabase', type: 'POST', dataType: 'json', data: payload })
            .done(function (response) {
                if (!response || response.isSuccess !== true) {
                    showAlert($modalAlert, (response && response.errorMessage) || UNEXPECTED_ERROR, 'error');
                    return;
                }

                modal.hide();
                DBPulse.toast(isAdd
                    ? payload.ServiceName.toUpperCase() + ' veritabanı eklendi.'
                    : payload.ServiceName + ' veritabanı güncellendi.', 'success');

                if (isAdd) { refreshDatabaseOptions(); }
                if (lastRequest) { loadDatabases(lastRequest.request, lastRequest.context); }
            })
            .fail(function (xhr) { showAlert($modalAlert, errorFromXhr(xhr), 'error'); })
            .always(function () { $saveButton.prop('disabled', false); });
    });

    /** Yeni eklenen veritabanının Database combo'sunda görünmesi için listeyi tazeler. */
    function refreshDatabaseOptions() {
        $.ajax({ url: '/Management/GetDatabases', type: 'GET', dataType: 'json', data: { database: '', status: '' } })
            .done(function (rows) {
                var selected = $database.val();
                $database.find('option').not('[value=""]').remove();
                $.each(rows || [], function (_, row) {
                    $database.append($('<option>', { value: row.id, text: row.serviceName }));
                });
                $database.val(selected).trigger('change.select2');
            });
    }
})(jQuery);
