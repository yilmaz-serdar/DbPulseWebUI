/* SchemaAnalysis/Index sayfasına özel script */
(function ($) {
    'use strict';

    var MAX_RANGE_DAYS = 7;
    var UNEXPECTED_ERROR = 'Beklenmedik bir hata oluştu. Lütfen daha sonra tekrar deneyin.';

    // Her gün için ayrı renk (ilk renk Akbank kırmızısı)
    var DAY_COLORS = ['#DC0005', '#1F5FBF', '#E0A100', '#14967A', '#7B4BC4', '#E8730C', '#2B9FD9', '#5A6270'];

    var $database = $('#databaseSelect');
    var $schema = $('#schemaSelect');
    var $dmlType = $('#dmlTypeSelect');
    var $startDate = $('#startDate');
    var $endDate = $('#endDate');
    var $alert = $('#filterAlert');
    var $resultPanel = $('#resultPanel');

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
    }

    function resetSchema(placeholder) {
        $schema.empty().append($('<option>', { value: '', text: placeholder })).prop('disabled', true);
    }

    function fillSchemas(items) {
        $schema.empty().append($('<option>', { value: '', text: 'Seçiniz' }));
        $.each(items, function (_, item) {
            // KeyValuePair -> { key: schemaId, value: schemaName }
            $schema.append($('<option>', { value: item.key, text: item.value }));
        });
        $schema.prop('disabled', false);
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
        resetSchema('Önce database seçiniz');

        if (!$database.val()) { return; }

        var dbName = selectedDbName();

        $.ajax({
            url: '/SchemaAnalysis/GetSchemas',
            type: 'GET',
            dataType: 'json',
            data: { dbName: dbName }
        })
            .done(function (schemas) {
                if (!schemas || schemas.length === 0) {
                    resetSchema('Şema bulunamadı');
                    showAlert(dbName + ' veritabanı ile ilişkili şema bulunmamaktadır.', 'warning');
                    return;
                }
                fillSchemas(schemas);
            })
            .fail(function (xhr) { showAlert(ajaxErrorMessage(xhr), 'error'); });
    });

    $schema.on('change', function () {
        hideResults();
        hideAlert();
    });

    // DML tipi ya da tarih değişince eski sonuç yanıltıcı olmasın diye panel gizlenir
    $dmlType.on('change', function () {
        hideResults();
    });

    $startDate.add($endDate).on('change', function () {
        hideResults();
        var error = validateDateRange();
        if (error) { showAlert(error, 'warning'); } else { hideAlert(); }
    });

    /* ---------- Analiz ---------- */
    $('#schemaAnalysisForm').on('submit', function (e) {
        e.preventDefault();
        hideAlert();

        if (!$database.val()) { showAlert('Lütfen bir database seçin.', 'warning'); return; }
        if (!$schema.val()) { showAlert('Lütfen bir şema seçin.', 'warning'); return; }
        if (!$dmlType.val()) { showAlert('Lütfen bir DML tipi seçin.', 'warning'); return; }

        var dateError = validateDateRange();
        if (dateError) { showAlert(dateError, 'warning'); return; }

        var request = {
            dbName: selectedDbName(),
            schemaId: $schema.val(),
            dmlType: $dmlType.val(),
            startDate: $startDate.val(),
            endDate: $endDate.val()
        };
        var context = {
            db: request.dbName,
            schema: $schema.find('option:selected').text(),
            dmlType: request.dmlType,
            start: formatInputDate(request.startDate),
            end: formatInputDate(request.endDate)
        };

        $.ajax({
            url: '/SchemaAnalysis/GetUsageStatsByHour',
            type: 'GET',
            dataType: 'json',
            data: request
        })
            .done(function (response) {
                var usageStats = response && response.usageStats;
                if (!usageStats || usageStats.length === 0) {
                    hideResults();
                    showAlert('Seçilen kriterlere uygun kullanım verisi bulunamadı.', 'warning');
                    return;
                }
                renderResults(usageStats, context);
            })
            .fail(function (xhr) {
                hideResults();
                showAlert(ajaxErrorMessage(xhr), 'error');
            });
    });

    function renderResults(usageStats, context) {
        $('#resultContext').empty().append(
            $('<span class="crumb">').text(context.db), '›',
            $('<span class="crumb crumb--schema">').text(context.schema),
            $('<span>').text('· ' + context.start + ' – ' + context.end)
        );
        $('#dmlBadge').text(context.dmlType);
        $('#summaryScope').text('(' + context.dmlType + ' işlemleri)');

        // Grafik gizli panelde doğru boyutlanamayacağı için önce panel açılır
        $resultPanel.prop('hidden', false);
        renderChart(usageStats);
        renderSummary(usageStats);
        $('html, body').animate({ scrollTop: $resultPanel.offset().top - 80 }, 300);
    }

    /* ---------- Chart.js line chart: X = zaman, Y = count, her gün ayrı renk ---------- */
    function renderChart(days) {
        var labels = days[0].hourlyObjectStats.map(function (s) { return s.time; });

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

    /* ---------- Özet bilgiler ---------- */
    function renderSummary(days) {
        var dayCount = days.length;
        var total = 0;
        var hourTotals = new Array(24).fill(0);
        var peakSlot = { count: -1 };
        var dayTotals = [];

        days.forEach(function (day) {
            var dayTotal = 0;
            day.hourlyObjectStats.forEach(function (s) {
                var hour = parseInt(s.time.split(/[.:]/)[0], 10);
                hourTotals[hour] += s.count;
                dayTotal += s.count;
                if (s.count > peakSlot.count) { peakSlot = { count: s.count, time: s.time, date: day.date }; }
            });
            total += dayTotal;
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

        renderDayCompare(dayTotals, peakDay.total);
    }

    /** Her günün toplamını grafikteki rengiyle ve bir önceki güne göre değişimiyle listeler. */
    function renderDayCompare(dayTotals, maxTotal) {
        var $list = $('#dayCompareList').empty();

        dayTotals.forEach(function (day, index) {
            var color = DAY_COLORS[index % DAY_COLORS.length];
            var pct = maxTotal > 0 ? (day.total / maxTotal) * 100 : 0;
            var $delta = $('<span class="day-row__delta">');

            if (index === 0) {
                $delta.text('—');
            } else {
                var prev = dayTotals[index - 1].total;
                var change = prev > 0 ? ((day.total - prev) / prev) * 100 : 0;
                $delta.text((change > 0 ? '▲ %' : change < 0 ? '▼ %' : '%') + Math.abs(change).toFixed(1))
                    .addClass(change > 0 ? 'day-row__delta--up' : change < 0 ? 'day-row__delta--down' : '')
                    .attr('title', 'Önceki güne göre değişim');
            }

            $list.append(
                $('<li class="day-row">').append(
                    $('<span class="day-row__date">').append($('<i>').css('background', color), $('<span>').text(day.date)),
                    $('<span class="day-row__track">').append($('<span class="day-row__fill">').css({ width: pct + '%', background: color })),
                    $('<span class="day-row__total">').text(numberFormat.format(day.total)),
                    $delta
                )
            );
        });
    }

    // Sayfa açılışında tarih aralığı varsayılanını doğrula
    var initialError = validateDateRange();
    if (initialError) { showAlert(initialError, 'warning'); }
})(jQuery);
