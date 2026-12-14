/* Login/Index sayfasına özel script */
(function ($) {
    'use strict';

    var UNEXPECTED_ERROR = 'Beklenmedik bir hata oluştu. Lütfen daha sonra tekrar deneyin.';
    var $form = $('#loginForm');
    var $userId = $('#userId');
    var $password = $('#userPassword');
    var $message = $('#loginMessage');
    var $button = $('#loginButton');

    function showMessage(text) {
        $message.text(text).prop('hidden', false);
    }

    function clearMessage() {
        $message.text('').prop('hidden', true);
    }

    $('#togglePassword').on('click', function () {
        var isHidden = $password.attr('type') === 'password';
        $password.attr('type', isHidden ? 'text' : 'password');
        $(this).text(isHidden ? 'Gizle' : 'Göster')
            .attr('aria-label', isHidden ? 'Şifreyi gizle' : 'Şifreyi göster');
    });

    $userId.add($password).on('input', clearMessage);

    $form.on('submit', function (e) {
        e.preventDefault();
        clearMessage();

        var userId = $.trim($userId.val());
        var password = $password.val();

        if (!userId || !password) {
            showMessage('Lütfen sicil ve şifre bilgilerinizi girin.');
            (userId ? $password : $userId).trigger('focus');
            return;
        }

        $button.prop('disabled', true);

        $.ajax({
            url: '/Login/Authenticate',
            type: 'POST',
            dataType: 'json',
            data: {
                UserId: userId,
                UserPassword: password,
                __RequestVerificationToken: $form.find('input[name="__RequestVerificationToken"]').val()
            }
        })
            .done(function (response) {
                if (!response || response.returnCode === undefined || response.returnCode === null) {
                    showMessage(UNEXPECTED_ERROR);
                    return;
                }

                if (Number(response.returnCode) === 0) {
                    window.location.href = '/ObjectAnalysis/Index';
                    return;
                }

                showMessage(response.returnMessage || UNEXPECTED_ERROR);
            })
            .fail(function () {
                showMessage(UNEXPECTED_ERROR);
            })
            .always(function () {
                $button.prop('disabled', false);
            });
    });
})(jQuery);
