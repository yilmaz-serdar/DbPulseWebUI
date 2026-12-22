/* ObjectAnalysis/Index sayfasına özel script */
(function ($) {
    'use strict';

    var MAX_RANGE_DAYS = 7;
    var UNEXPECTED_ERROR = 'Beklenmedik bir hata oluştu. Lütfen daha sonra tekrar deneyin.';

    // Her gün için ayrı renk (ilk renk Pulse kırmızısı)
    var DAY_COLORS = ['#DC0005', '#1F5FBF', '#E0A100', '#14967A', '#7B4BC4', '#E8730C', '#2B9FD9', '#5A6270'];
    var TYPE_COLORS = { SELECT: '#1F5FBF', INSERT: '#14967A', UPDATE: '#E0A100', DELETE: '#DC0005' };
    var TYPE_KEYS = {
        ALL: 'allUsageStats',
        SELECT: 'usageStatsForSelect',
        INSERT: 'usageStatsForInsert',
        UPDATE: 'usageStatsForUpdate',
        DELETE: 'usageStatsForDelete'
    };

    var $database = $('#databaseSelect');
    var $schema = $('#schemaSelect');
    var $object = $('#objectSelect');
    var $startDate = $('#startDate');
    var $endDate = $('#endDate');
    var $alert = $('#filterAlert');
    var $resultPanel = $('#resultPanel');

    var usageData = null;
    var lastExport = null; // Ekranda gösterilen analizin parametreleri (Excel aktarımı için)
    var activeType = 'ALL';
    var chart = null;
    var numberFormat = new Intl.NumberFormat('tr-TR');

    /* ---------- Yardımcılar ---------- */
    function showAlert(message, type) {
        $alert.removeClass('filter-alert--warning filter-alert--error')
            .addClass('filter-alert--' + (type || 'warning'))
            .text(message)
            .prop('hidden', false);
    }

    function hideAlert() {
        $alert.prop('hidden', true).text('');
    }

    function hideResults() {
        $resultPanel.prop('hidden', true);
        usageData = null;
        lastExport = null;
    }

    function resetSelect($select, placeholder) {
        $select.empty().append($('<option>', { value: '', text: placeholder })).prop('disabled', true);
    }

    function fillSelect($select, items) {
        $select.empty().append($('<option>', { value: '', text: 'Seçiniz' }));
        $.each(items, function (_, item) {
            // KeyValuePair -> { key, value }
            $select.append($('<option>', { value: item.key, text: item.value }));
        });
        $select.prop('disabled', false);
    }

    function selectedDbName() {
        return $database.find('option:selected').data('name') || '';
    }

    function parseInputDate(value) {
        if (!value) { return null; }
        var parts = value.split('-');
        return new Date(Number(parts[0]), Number(parts[1]) - 1, Number(parts[2]));
    }

    function formatInputDate(value) {
        var d = parseInputDate(value);
        return d ? d.toLocaleDateString('tr-TR') : '';
    }

    function ajaxErrorMessage(xhr) {
        return (xhr && xhr.responseJSON && xhr.responseJSON.returnMessage) || UNEXPECTED_ERROR;
    }

    /** Tarih aralığını kontrol eder; hata varsa mesajı döner. */
    function validateDateRange() {
        var start = parseInputDate($startDate.val());
        var end = parseInputDate($endDate.val());

        if (!start || !end) { return 'Lütfen başlangıç ve bitiş tarihlerini seçin.'; }
        if (start > end) { return 'Başlangıç tarihi bitiş tarihinden sonra olamaz.'; }

        var diffDays = Math.round((end - start) / 86400000);
        if (diffDays > MAX_RANGE_DAYS) {
            return 'Seçilebilecek en geniş tarih aralığı ' + MAX_RANGE_DAYS + ' gündür. Lütfen aralığı daraltın.';
        }
        return null;
    }

    /* ---------- Combo olayları ---------- */
    $database.on('change', function () {
        hideResults();
        hideAlert();
        resetSelect($schema, 'Önce database seçiniz');
        resetSelect($object, 'Önce şema seçiniz');

        if (!$database.val()) { return; }

        $.ajax({
            url: '/ObjectAnalysis/GetSchemas',
            type: 'GET',
            dataType: 'json',
            data: { dbName: selectedDbName() }
        })
            .done(function (schemas) {
                if (!schemas || schemas.length === 0) {
                    resetSelect($schema, 'Şema bulunamadı');
                    showAlert(selectedDbName() + ' veritabanı ile ilişkili şema bulunmamaktadır.', 'warning');
                    return;
                }
                fillSelect($schema, schemas);
            })
            .fail(function (xhr) { showAlert(ajaxErrorMessage(xhr), 'error'); });
    });

    $schema.on('change', function () {
        hideResults();
        hideAlert();
        resetSelect($object, 'Önce şema seçiniz');

        if (!$schema.val()) { return; }

        var schemaName = $schema.find('option:selected').text();

        $.ajax({
            url: '/ObjectAnalysis/GetObjects',
            type: 'GET',
            dataType: 'json',
            data: { dbName: selectedDbName(), schemaId: $schema.val() }
        })
            .done(function (objects) {
                if (!objects || objects.length === 0) {
                    resetSelect($object, 'Obje bulunamadı');
                    showAlert(schemaName + ' şeması ile ilişkili obje bulunmamaktadır.', 'warning');
                    return;
                }
                fillSelect($object, objects);
            })
            .fail(function (xhr) { showAlert(ajaxErrorMessage(xhr), 'error'); });
    });

    $object.on('change', function () {
        hideResults();
        hideAlert();
    });

    $startDate.add($endDate).on('change', function () {
        hideResults();
        var error = validateDateRange();
        if (error) { showAlert(error, 'warning'); } else { hideAlert(); }
    });

    /* ---------- Analiz ---------- */
    $('#analysisForm').on('submit', function (e) {
        e.preventDefault();
        hideAlert();

        if (!$database.val()) { showAlert('Lütfen bir database seçin.', 'warning'); return; }
        if (!$schema.val()) { showAlert('Lütfen bir şema seçin.', 'warning'); return; }
        if (!$object.val()) { showAlert('Lütfen bir obje seçin.', 'warning'); return; }

        var dateError = validateDateRange();
        if (dateError) { showAlert(dateError, 'warning'); return; }

        var request = {
            dbName: selectedDbName(),
            objectId: $object.val(),
            startDate: $startDate.val(),
            endDate: $endDate.val()
        };
        var context = {
            db: selectedDbName(),
            schema: $schema.find('option:selected').text(),
            object: $object.find('option:selected').text(),
            start: formatInputDate(request.startDate),
            end: formatInputDate(request.endDate)
        };

        $.ajax({
            url: '/ObjectAnalysis/GetUsageStatsByHour',
            type: 'GET',
            dataType: 'json',
            data: request
        })
            .done(function (response) {
                if (!response || !response.allUsageStats || response.allUsageStats.length === 0) {
                    hideResults();
                    showAlert('Seçilen kriterlere uygun kullanım verisi bulunamadı.', 'warning');
                    return;
                }
                usageData = response;
                lastExport = { request: request, context: context };
                renderResults(context);
            })
            .fail(function (xhr) {
                hideResults();
                showAlert(ajaxErrorMessage(xhr), 'error');
            });
    });

    $('.type-switch__btn').on('click', function () {
        activeType = $(this).data('type');
        $('.type-switch__btn').removeClass('is-active');
        $(this).addClass('is-active');
        renderChart();
    });

    /* ---------- Excel'e aktarım (xlsx.js / SheetJS, tamamen önyüzde) ---------- */
    var EXPORT_TYPES = ['ALL', 'SELECT', 'INSERT', 'UPDATE'];
    var EXPORT_HEADERS = ['TARİH', 'SAAT', 'ADET'];
    var EXCEL_EPOCH_UTC = Date.UTC(1899, 11, 30);

    /** "dd.MM.yyyy" -> Excel tarih seri numarası (saat dilimi etkisi olmaması için UTC ile hesaplanır). */
    function toExcelDate(text) {
        var p = (text || '').split('.');
        if (p.length !== 3) { return null; }
        return (Date.UTC(Number(p[2]), Number(p[1]) - 1, Number(p[0])) - EXCEL_EPOCH_UTC) / 86400000;
    }

    /** "HH.mm" -> gün kesri (Excel saat değeri). */
    function toExcelTime(text) {
        var p = (text || '').split(/[.:]/);
        if (p.length < 2) { return null; }
        return (Number(p[0]) * 60 + Number(p[1])) / 1440;
    }

    function buildUsageSheet(days) {
        var rows = [EXPORT_HEADERS];
        days.forEach(function (day) {
            var date = toExcelDate(day.date);
            day.hourlyObjectStats.forEach(function (s) {
                var time = toExcelTime(s.time);
                rows.push([
                    date === null ? { t: 's', v: day.date } : { t: 'n', v: date, z: 'dd.mm.yyyy' },
                    time === null ? { t: 's', v: s.time } : { t: 'n', v: time, z: 'hh:mm' },
                    { t: 'n', v: s.count, z: '#,##0' }
                ]);
            });
        });

        var sheet = XLSX.utils.aoa_to_sheet(rows);
        sheet['!cols'] = [{ wch: 12 }, { wch: 8 }, { wch: 12 }];
        sheet['!autofilter'] = { ref: XLSX.utils.encode_range({ s: { r: 0, c: 0 }, e: { r: rows.length - 1, c: EXPORT_HEADERS.length - 1 } }) };
        return sheet;
    }

    function safeFilePart(text) {
        return String(text || '').replace(/[\\/:*?"<>|\s]+/g, '_');
    }

    $('#exportExcelButton').on('click', function () {
        if (!usageData || !lastExport) { return; }
        if (typeof XLSX === 'undefined') {
            showAlert('Excel kütüphanesi yüklenemedi. Sayfayı yenileyip tekrar deneyin.', 'error');
            return;
        }

        var workbook = XLSX.utils.book_new();
        EXPORT_TYPES.forEach(function (type) {
            XLSX.utils.book_append_sheet(workbook, buildUsageSheet(usageData[TYPE_KEYS[type]] || []), type);
        });

        var req = lastExport.request;
        var fileName = ['KullanimAnalizi', safeFilePart(lastExport.context.db), safeFilePart(lastExport.context.object),
            req.startDate.replace(/-/g, '') + '-' + req.endDate.replace(/-/g, '')].join('_') + '.xlsx';

        XLSX.writeFile(workbook, fileName, { compression: true });
    });

    function renderResults(context) {
        $('#resultContext').empty().append(
            $('<span class="crumb">').text(context.db), '›',
            $('<span class="crumb">').text(context.schema), '›',
            $('<span class="crumb crumb--obj">').text(context.object),
            $('<span>').text('· ' + context.start + ' – ' + context.end)
        );

        $resultPanel.prop('hidden', false);
        renderChart();
        renderSummary();
        $('html, body').animate({ scrollTop: $resultPanel.offset().top - 80 }, 300);
    }

    /* ---------- Chart.js line chart ---------- */
    function renderChart() {
        if (!usageData) { return; }

        var days = usageData[TYPE_KEYS[activeType]] || [];
        var labels = days.length ? days[0].hourlyObjectStats.map(function (s) { return s.time; }) : [];

        var datasets = days.map(function (day, index) {
            var color = DAY_COLORS[index % DAY_COLORS.length];
            return {
                label: day.date,
                data: day.hourlyObjectStats.map(function (s) { return s.count; }),
                borderColor: color,
                backgroundColor: color,
                borderWidth: 2,
                pointRadius: 0,
                pointHoverRadius: 4,
                tension: 0.35
            };
        });

        if (chart) {
            chart.data.labels = labels;
            chart.data.datasets = datasets;
            chart.update();
            return;
        }

        chart = new Chart(document.getElementById('usageChart'), {
            type: 'line',
            data: { labels: labels, datasets: datasets },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: { mode: 'index', intersect: false },
                plugins: {
                    legend: {
                        position: 'top',
                        align: 'end',
                        labels: { usePointStyle: true, pointStyle: 'circle', boxWidth: 8, boxHeight: 8, padding: 16, color: '#3D434B' }
                    },
                    tooltip: {
                        backgroundColor: '#1F2328',
                        padding: 10,
                        cornerRadius: 8,
                        callbacks: {
                            title: function (items) { return 'Saat ' + items[0].label; },
                            label: function (item) { return ' ' + item.dataset.label + ': ' + numberFormat.format(item.parsed.y); }
                        }
                    }
                },
                scales: {
                    x: {
                        title: { display: true, text: 'Zaman (20 dk periyot)', color: '#6B7280' },
                        grid: { display: false },
                        ticks: { color: '#6B7280', maxRotation: 0, autoSkip: true, maxTicksLimit: 13 }
                    },
                    y: {
                        title: { display: true, text: 'İşlem Adedi (Count)', color: '#6B7280' },
                        beginAtZero: true,
                        grid: { color: '#EEF0F3' },
                        ticks: { color: '#6B7280', callback: function (v) { return numberFormat.format(v); } }
                    }
                }
            }
        });
    }

    /* ---------- Özet bilgiler (ALL baz alınır) ---------- */
    function sumDays(days) {
        return days.reduce(function (total, day) {
            return total + day.hourlyObjectStats.reduce(function (t, s) { return t + s.count; }, 0);
        }, 0);
    }

    function renderSummary() {
        var allDays = usageData.allUsageStats;
        var dayCount = allDays.length;
        var total = sumDays(allDays);

        // Saat bazında (00-23) gün ortalaması: 20 dk'lık periyotlar saate toplanır
        var hourTotals = new Array(24).fill(0);
        var peakSlot = { count: -1 };
        var dayTotals = [];

        allDays.forEach(function (day) {
            var dayTotal = 0;
            day.hourlyObjectStats.forEach(function (s) {
                var hour = parseInt(s.time.split(/[.:]/)[0], 10);
                hourTotals[hour] += s.count;
                dayTotal += s.count;
                if (s.count > peakSlot.count) { peakSlot = { count: s.count, time: s.time, date: day.date }; }
            });
            dayTotals.push({ date: day.date, total: dayTotal });
        });

        var hourAvgs = hourTotals.map(function (t) { return t / dayCount; });
        var peakHour = hourAvgs.indexOf(Math.max.apply(null, hourAvgs));
        var lowHour = hourAvgs.indexOf(Math.min.apply(null, hourAvgs));
        var peakDay = dayTotals.reduce(function (a, b) { return b.total > a.total ? b : a; });

        function hourRange(h) {
            var pad = function (n) { return (n < 10 ? '0' : '') + n; };
            return pad(h) + ':00 – ' + pad((h + 1) % 24) + ':00';
        }

        $('#sumTotal').text(numberFormat.format(total));
        $('#sumTotalHint').text(dayCount + ' gün');
        $('#sumDailyAvg').text(numberFormat.format(Math.round(total / dayCount)));
        $('#sumPeakHour').text(hourRange(peakHour));
        $('#sumPeakHourHint').text('Ort. ' + numberFormat.format(Math.round(hourAvgs[peakHour])) + ' işlem/saat');
        $('#sumLowHour').text(hourRange(lowHour));
        $('#sumLowHourHint').text('Ort. ' + numberFormat.format(Math.round(hourAvgs[lowHour])) + ' işlem/saat');
        $('#sumPeakDay').text(peakDay.date);
        $('#sumPeakDayHint').text(numberFormat.format(peakDay.total) + ' işlem');
        $('#sumPeakSlot').text(numberFormat.format(peakSlot.count));
        $('#sumPeakSlotHint').text(peakSlot.date + ' · ' + peakSlot.time);

        renderBreakdown(total);
    }

    function renderBreakdown(total) {
        var $bar = $('#breakdownBar').empty();
        var $legend = $('#breakdownLegend').empty();

        ['SELECT', 'INSERT', 'UPDATE', 'DELETE'].forEach(function (type) {
            var typeTotal = sumDays(usageData[TYPE_KEYS[type]] || []);
            var pct = total > 0 ? (typeTotal / total) * 100 : 0;

            $bar.append($('<span>').css({ width: pct + '%', background: TYPE_COLORS[type] }).attr('title', type));
            $legend.append(
                $('<span>').append(
                    $('<i>').css('background', TYPE_COLORS[type]),
                    type + ' ',
                    $('<b>').text('%' + pct.toFixed(1)),
                    $('<span class="text-muted">').text(' (' + numberFormat.format(typeTotal) + ')')
                )
            );
        });
    }

    // Sayfa açılışında tarih aralığı varsayılanını doğrula
    var initialError = validateDateRange();
    if (initialError) { showAlert(initialError, 'warning'); }
})(jQuery);
