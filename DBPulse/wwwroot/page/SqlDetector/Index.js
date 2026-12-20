/* SqlDetector/Index sayfasına özel script */
(function ($) {
    'use strict';

    var PAGE_SIZE = 20;
    var UNEXPECTED_ERROR = 'Beklenmedik bir hata oluştu. Lütfen daha sonra tekrar deneyin.';
    var DML_CLASSES = { SELECT: 'dml-tag--select', INSERT: 'dml-tag--insert', UPDATE: 'dml-tag--update', DELETE: 'dml-tag--delete' };

    var $database = $('#databaseSelect');
    var $schema = $('#schemaSelect');
    var $object = $('#objectSelect');
    var $dmlType = $('#dmlTypeSelect');
    var $sqlId = $('#sqlIdInput');
    var $startDate = $('#startDate');
    var $endDate = $('#endDate');
    var $alert = $('#filterAlert');
    var $resultPanel = $('#resultPanel');

    var numberFormat = new Intl.NumberFormat('tr-TR');
    var decimalFormat = new Intl.NumberFormat('tr-TR', { minimumFractionDigits: 3, maximumFractionDigits: 3 });

    // DataTables Türkçe dil ayarları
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
    function showAlert(message, type) {
        $alert.removeClass('filter-alert--warning filter-alert--error')
            .addClass('filter-alert--' + (type || 'warning'))
            .text(message)
            .prop('hidden', false);
    }

    function hideAlert() { $alert.prop('hidden', true).text(''); }
    function hideResults() { $resultPanel.prop('hidden', true); }

    function resetSelect($select, placeholder) {
        $select.empty().append($('<option>', { value: '', text: placeholder })).prop('disabled', true);
    }

    function fillSelect($select, items, placeholder) {
        $select.empty().append($('<option>', { value: '', text: placeholder }));
        $.each(items, function (_, item) {
            // KeyValuePair -> { key: id, value: ad }
            $select.append($('<option>', { value: item.key, text: item.value }));
        });
        $select.prop('disabled', false);
    }

    function selectedDbName() { return $database.find('option:selected').data('name') || ''; }

    function parseInputDate(value) {
        if (!value) { return null; }
        var parts = value.split('-');
        return new Date(Number(parts[0]), Number(parts[1]) - 1, Number(parts[2]));
    }

    function formatInputDate(value) {
        var d = parseInputDate(value);
        return d ? d.toLocaleDateString('tr-TR') : '';
    }

    /** "dd.MM.yyyy HH:mm[:ss]" -> sıralanabilir "yyyyMMddHHmmss" */
    function sortableDate(text) {
        var m = /^(\d{2})\.(\d{2})\.(\d{4})\s+(\d{2}):(\d{2})(?::(\d{2}))?/.exec(text || '');
        return m ? m[3] + m[2] + m[1] + m[4] + m[5] + (m[6] || '00') : '';
    }

    function ajaxErrorMessage(xhr) {
        return (xhr && xhr.responseJSON && xhr.responseJSON.returnMessage) || UNEXPECTED_ERROR;
    }

    function escapeHtml(value) {
        return String(value == null ? '' : value)
            .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;').replace(/'/g, '&#39;');
    }

    function dmlTag(value) {
        var type = String(value || '').toUpperCase();
        return '<span class="dml-tag ' + (DML_CLASSES[type] || '') + '">' + escapeHtml(type) + '</span>';
    }

    function emptyState(message) {
        return $('<div class="empty-state">').append($('<span class="empty-state__icon">').text('∅'), $('<span>').text(message));
    }

    function copyToClipboard(text, $button) {
        if (!navigator.clipboard) { DBPulse.toast('Tarayıcınız kopyalamayı desteklemiyor.', 'warning'); return; }
        navigator.clipboard.writeText(text).then(function () {
            var original = $button.text();
            $button.text('Kopyalandı ✓');
            setTimeout(function () { $button.text(original); }, 1500);
        });
    }

    function validateDateRange() {
        var start = parseInputDate($startDate.val());
        var end = parseInputDate($endDate.val());
        if (!start || !end) { return 'Lütfen başlangıç ve bitiş tarihlerini seçin.'; }
        if (start > end) { return 'Başlangıç tarihi bitiş tarihinden sonra olamaz.'; }
        return null; // Tarih aralığı için üst sınır yoktur
    }

    /* ---------- Sonuç grid'i (DataTables, sayfa başına 20 kayıt) ---------- */
    var resultTable = new DataTable('#resultTable', {
        data: [],
        pageLength: PAGE_SIZE,
        lengthChange: false,
        order: [[3, 'desc']],
        language: DT_LANGUAGE,
        columns: [
            { data: 'sqlId', render: function (d, type) { return type === 'display' ? '<span class="sql-id-chip mono">' + escapeHtml(d) + '</span>' : d; } },
            { data: 'objectName', render: function (d, type) { return type === 'display' ? '<strong>' + escapeHtml(d) + '</strong>' : d; } },
            { data: 'dmlType', render: function (d, type) { return type === 'display' ? dmlTag(d) : d; } },
            { data: 'createdAt', type: 'string', render: function (d, type) { return type === 'sort' || type === 'type' ? sortableDate(d) : escapeHtml(d); } },
            {
                data: null, orderable: false, searchable: false, className: 'text-end',
                render: function () {
                    return '<button type="button" class="btn-detail" title="Detayı görüntüle">' +
                        '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/></svg>Detay</button>';
                }
            }
        ]
    });

    /* ---------- Combo olayları ---------- */
    $database.on('change', function () {
        hideResults();
        hideAlert();
        resetSelect($schema, 'Önce database seçiniz');
        resetSelect($object, 'Önce şema seçiniz');

        if (!$database.val()) { return; }
        var dbName = selectedDbName();

        $.ajax({ url: '/SqlDetector/GetSchemas', type: 'GET', dataType: 'json', data: { dbName: dbName } })
            .done(function (schemas) {
                if (!schemas || schemas.length === 0) {
                    resetSelect($schema, 'Şema bulunamadı');
                    showAlert(dbName + ' veritabanı ile ilişkili şema bulunmamaktadır.', 'warning');
                    return;
                }
                fillSelect($schema, schemas, 'Seçiniz');
            })
            .fail(function (xhr) { showAlert(ajaxErrorMessage(xhr), 'error'); });
    });

    $schema.on('change', function () {
        hideResults();
        hideAlert();
        resetSelect($object, 'Önce şema seçiniz');

        if (!$schema.val()) { return; }

        $.ajax({ url: '/SqlDetector/GetObjects', type: 'GET', dataType: 'json', data: { dbName: selectedDbName(), schemaId: $schema.val() } })
            .done(function (objects) {
                if (!objects || objects.length === 0) {
                    resetSelect($object, 'Obje bulunamadı');
                    return;
                }
                // Object opsiyonel: boş seçim tüm objeleri kapsar
                fillSelect($object, objects, 'Tümü');
            })
            .fail(function (xhr) { showAlert(ajaxErrorMessage(xhr), 'error'); });
    });

    $startDate.add($endDate).on('change', function () {
        var error = validateDateRange();
        if (error) { showAlert(error, 'warning'); } else { hideAlert(); }
    });

    /* ---------- Tara ---------- */
    $('#sqlDetectorForm').on('submit', function (e) {
        e.preventDefault();
        hideAlert();

        if (!$database.val()) { showAlert('Lütfen bir database seçin.', 'warning'); return; }
        if (!$schema.val()) { showAlert('Lütfen bir şema seçin.', 'warning'); return; }
        var dateError = validateDateRange();
        if (dateError) { showAlert(dateError, 'warning'); return; }

        var request = {
            dbName: selectedDbName(),
            schemaId: $schema.val(),
            startDate: $startDate.val(),
            endDate: $endDate.val(),
            objectId: $object.val() || '',
            dmlType: $dmlType.val() || 'ALL',
            sqlId: $.trim($sqlId.val())
        };
        var context = {
            db: request.dbName,
            schema: $schema.find('option:selected').text(),
            object: request.objectId ? $object.find('option:selected').text() : '',
            dmlType: request.dmlType,
            sqlId: request.sqlId,
            start: formatInputDate(request.startDate),
            end: formatInputDate(request.endDate)
        };

        $.ajax({ url: '/SqlDetector/GetObjectsCreated', type: 'GET', dataType: 'json', data: request })
            .done(function (rows) { renderResults(rows || [], context); })
            .fail(function (xhr) {
                hideResults();
                showAlert(ajaxErrorMessage(xhr), 'error');
            });
    });

    function renderResults(rows, context) {
        var $ctx = $('#resultContext').empty().append(
            $('<span class="crumb">').text(context.db), '›',
            $('<span class="crumb crumb--schema">').text(context.schema)
        );
        if (context.object) { $ctx.append('›', $('<span class="crumb">').text(context.object)); }
        if (context.dmlType && context.dmlType !== 'ALL') { $ctx.append($('<span class="crumb">').text('DML: ' + context.dmlType)); }
        if (context.sqlId) { $ctx.append($('<span class="crumb mono">').text('SQL ID: ' + context.sqlId)); }
        $ctx.append($('<span>').text('· ' + context.start + ' – ' + context.end));

        $('#resultCount').text(numberFormat.format(rows.length) + ' yeni sorgu');

        $resultPanel.prop('hidden', false);
        resultTable.search('').clear().rows.add(rows).draw();
        resultTable.columns.adjust();

        if (rows.length === 0) {
            showAlert('Seçilen kriterlere göre bu tarih aralığında ilk defa çalışmış sorgu bulunamadı.', 'warning');
        }
        $('html, body').animate({ scrollTop: $resultPanel.offset().top - 80 }, 300);
    }

    /* =========================================================
       Detay modalı
       ========================================================= */
    var modal = new bootstrap.Modal(document.getElementById('sqlDetailModal'));
    var current = null;      // { dbName, sqlId, row }
    var loadedTabs = {};     // Her SQL ID için sekmeler bir kez yüklenir

    var statTable = new DataTable('#statTable', {
        data: [],
        pageLength: PAGE_SIZE,
        lengthChange: false,
        searching: false,
        scrollX: true,
        order: [[1, 'desc']],
        language: DT_LANGUAGE,
        columns: [
            { data: 'instanceId', type: 'string' },
            { data: 'beginTime', type: 'string', render: function (d, type) { return type === 'sort' || type === 'type' ? sortableDate(d) : escapeHtml(d); } },
            { data: 'endTime', type: 'string', render: function (d, type) { return type === 'sort' || type === 'type' ? sortableDate(d) : escapeHtml(d); } },
            { data: 'schemaName' },
            { data: 'planHashValue', className: 'mono-cell' },
            numberColumn('buffer', numberFormat),
            numberColumn('elapsed', decimalFormat),
            numberColumn('rowDelta', numberFormat),
            numberColumn('executionsDelta', numberFormat),
            {
                data: 'sqlProfile',
                render: function (d, type) {
                    if (type !== 'display') { return d || ''; }
                    return d ? '<span class="profile-tag mono">' + escapeHtml(d) + '</span>' : '<span class="text-muted">—</span>';
                }
            }
        ]
    });

    function numberColumn(field, format) {
        return {
            data: field,
            className: 'text-end num',
            render: function (d, type) {
                var n = parseFloat(d);
                if (type === 'sort' || type === 'type') { return isNaN(n) ? 0 : n; }
                return isNaN(n) ? escapeHtml(d) : format.format(n);
            }
        };
    }

    $('#resultTable').on('click', '.btn-detail', function () {
        var row = resultTable.row($(this).closest('tr')).data();
        if (row) { openDetail(row); }
    });

    function openDetail(row) {
        current = { dbName: selectedDbName(), sqlId: row.sqlId, row: row };
        loadedTabs = {};

        $('#modalSqlId').text(row.sqlId);
        $('#modalContext').empty().append(
            $('<span class="crumb">').text(current.dbName), '›',
            $('<span class="crumb crumb--schema">').text($schema.find('option:selected').text()), '›',
            $('<span class="crumb">').text(row.objectName),
            $(dmlTag(row.dmlType)),
            $('<span>').text('· İlk tespit: ' + row.createdAt)
        );

        // Önceki SQL ID'nin verileri görünmesin
        statTable.clear().draw();
        $('#explainContainer, #planContainer, #machineContainer').empty();
        $('#sqlTextCode').empty();

        bootstrap.Tab.getOrCreateInstance(document.getElementById('tab-stat')).show();
        modal.show();
        loadTab('stat');
    }

    $('#sqlDetailModal').on('shown.bs.modal', function () { statTable.columns.adjust(); });

    $('.sql-tabs [data-bs-toggle="tab"]').on('shown.bs.tab', function () {
        var tab = $(this).data('tab');
        loadTab(tab);
        if (tab === 'stat') { statTable.columns.adjust(); }
    });

    function loadTab(tab) {
        if (!current || loadedTabs[tab]) { return; }
        var sqlId = current.sqlId;
        var params = { dbName: current.dbName, sqlId: sqlId };
        var config = TAB_LOADERS[tab];

        loadedTabs[tab] = true;
        $.ajax({ url: config.url, type: 'GET', dataType: 'json', data: params })
            .done(function (data) {
                if (!current || current.sqlId !== sqlId) { return; } // Modal başka bir SQL ID için açıldıysa
                config.render(data);
            })
            .fail(function (xhr) {
                loadedTabs[tab] = false; // Sekmeye tekrar gelindiğinde yeniden denensin
                DBPulse.toast(ajaxErrorMessage(xhr), 'error');
            });
    }

    var TAB_LOADERS = {
        stat: { url: '/SqlDetector/GetSqlPerformanceStats', render: renderStats },
        explain: { url: '/SqlDetector/GetExplainPlan', render: renderExplainPlan },
        query: { url: '/SqlDetector/GetSqlText', render: renderSqlText },
        plan: { url: '/SqlDetector/GetPlanHashValues', render: renderPlanHashValues },
        machine: { url: '/SqlDetector/GetMachines', render: renderMachines }
    };

    /* ---------- STAT ---------- */
    function renderStats(rows) {
        statTable.clear().rows.add(rows || []).draw();
        statTable.columns.adjust();
    }

    /* ---------- EXPLAIN PLAN (kolon başlıkları dinamik) ---------- */
    function renderExplainPlan(plan) {
        var $container = $('#explainContainer').empty();
        if (!plan || !plan.hasData || !plan.headers || !plan.data || plan.data.length === 0) {
            $container.append(emptyState('Bu SQL ID için execution plan bulunamadı.'));
            return;
        }

        var $headRow = $('<tr>');
        plan.headers.forEach(function (header) { $headRow.append($('<th>').text(String(header).toLocaleUpperCase('en-US'))); });

        var $body = $('<tbody>');
        plan.data.forEach(function (item) {
            var $tr = $('<tr>');
            plan.headers.forEach(function (header) {
                var value = item[header];
                var $td = $('<td>').text(value == null ? '' : value);
                if (header === 'Operation') { $td.addClass('plan-op'); }
                if (header === 'Name' && value) { $td.addClass('plan-name'); }
                $tr.append($td);
            });
            $body.append($tr);
        });

        $container.append(
            $('<div class="table-responsive">').append(
                $('<table class="table table-sm align-middle pulse-table pulse-table--compact explain-table">').append($('<thead>').append($headRow), $body)
            )
        );
    }

    /* ---------- QUERY: sql-formatter ile formatla, highlight.js ile renklendir ---------- */
    function renderSqlText(sqlText) {
        var $code = $('#sqlTextCode');
        if (!sqlText) {
            $code.text('-- Bu SQL ID için SQL metni bulunamadı.');
            return;
        }

        var formatted = sqlText;
        try {
            formatted = sqlFormatter.format(sqlText, { language: 'plsql', keywordCase: 'upper', tabWidth: 4, linesBetweenQueries: 2 });
        } catch (err) {
            // Formatlanamayan ifadeler olduğu gibi gösterilir
        }

        $code.text(formatted).removeAttr('data-highlighted');
        hljs.highlightElement($code[0]);
    }

    $('#copySqlTextButton').on('click', function () { copyToClipboard($('#sqlTextCode').text(), $(this)); });
    $('#copySqlIdButton').on('click', function () { if (current) { copyToClipboard(current.sqlId, $(this)); } });

    /* ---------- PLAN ---------- */
    function renderPlanHashValues(values) {
        renderValueList($('#planContainer'), values, 'Plan Hash Value', 'Bu SQL ID için plan hash value bulunamadı.',
            'Sorgunun çalıştığı farklı execution plan\'ları. Birden fazla değer plan değişikliğine işaret eder.');
    }

    /* ---------- MACHINE ---------- */
    function renderMachines(values) {
        renderValueList($('#machineContainer'), values, 'Machine', 'Bu SQL ID\'yi çalıştıran makine bulunamadı.',
            'Sorguyu çalıştıran istemci makineler.');
    }

    function renderValueList($container, values, label, emptyMessage, hint) {
        $container.empty();
        if (!values || values.length === 0) {
            $container.append(emptyState(emptyMessage));
            return;
        }

        var $list = $('<ul class="value-list">');
        values.forEach(function (value, index) {
            $list.append($('<li class="value-list__item">').append(
                $('<span class="value-list__index">').text(index + 1),
                $('<span class="value-list__value mono">').text(value)
            ));
        });

        $container.append(
            $('<div class="value-list__head">').append(
                $('<strong>').text(numberFormat.format(values.length) + ' ' + label),
                $('<span>').text(hint)
            ),
            $list
        );
    }

    // Sayfa açılışında tarih aralığı varsayılanını doğrula
    var initialError = validateDateRange();
    if (initialError) { showAlert(initialError, 'warning'); }
})(jQuery);
