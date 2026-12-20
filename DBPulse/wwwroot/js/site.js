/* =========================================================
   DB Pulse - Ortak script (tüm sayfalar)
   - Ajax çağrıları sırasında kalp ritmi loading'ini gösterir
   - Oturum düşmüşse (401) Login sayfasına yönlendirir
   - Basit bildirim (toast) yardımcı fonksiyonu sağlar
   - .js-searchable combo'larını arama yapılabilir hale getirir (Select2)
   ========================================================= */
window.DBPulse = (function ($) {
    'use strict';

    var MIN_LOADER_MS = 450; // Çok hızlı yanıtlarda loader'ın göz kırpmasını önler
    var activeRequests = 0;
    var shownAt = 0;
    var hideTimer = null;
    var $loader = $('#pulseLoader');

    function showLoader() {
        clearTimeout(hideTimer);
        if (!$loader.hasClass('is-visible')) {
            shownAt = Date.now();
            $loader.addClass('is-visible').attr('aria-hidden', 'false');
        }
    }

    function hideLoader() {
        var elapsed = Date.now() - shownAt;
        hideTimer = setTimeout(function () {
            $loader.removeClass('is-visible').attr('aria-hidden', 'true');
        }, Math.max(0, MIN_LOADER_MS - elapsed));
    }

    $.ajaxSetup({ headers: { 'X-Requested-With': 'XMLHttpRequest' } });

    $(document)
        .ajaxSend(function () { activeRequests++; showLoader(); })
        .ajaxComplete(function () {
            activeRequests = Math.max(0, activeRequests - 1);
            if (activeRequests === 0) { hideLoader(); }
        })
        .ajaxError(function (event, xhr) {
            if (xhr.status === 401) {
                window.location.href = '/Login/Index';
            }
        });

    function toast(message, type) {
        var $toast = $('<div class="app-toast" role="alert"></div>')
            .addClass('app-toast--' + (type || 'info'))
            .text(message);
        $('#toastHost').append($toast);
        setTimeout(function () {
            $toast.fadeOut(250, function () { $toast.remove(); });
        }, 4500);
    }

    /**
     * Combo'ları Select2 ile arama yapılabilir hale getirir.
     * Select2 alttaki <select>'i izlediği için sayfa script'lerindeki
     * empty()/append()/prop('disabled') ve 'change' olayları aynen çalışmaya devam eder.
     */
    function initSearchableSelects(context) {
        if (!$.fn.select2) { return; }
        $(context || document).find('select.js-searchable').each(function () {
            var $select = $(this);
            if ($select.hasClass('select2-hidden-accessible')) { return; }
            $select.select2({
                theme: 'bootstrap-5',
                language: 'tr',
                width: '100%',
                dropdownParent: $select.closest('.modal').length ? $select.closest('.modal') : $(document.body)
            });
        });
    }

    // Açılan listede arama kutusuna doğrudan odaklan
    $(document).on('select2:open', function () {
        var search = document.querySelector('.select2-container--open .select2-search__field');
        if (search) { search.focus(); }
    });

    initSearchableSelects();

    return { showLoader: showLoader, hideLoader: hideLoader, toast: toast, initSearchableSelects: initSearchableSelects };
})(jQuery);
