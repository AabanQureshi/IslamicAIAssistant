// IslamCopilot auth page enhancers — small vanilla JS for static-SSR forms.
(function () {
    'use strict';

    // Show/hide password toggle. data-show-pw="<input id>"
    document.querySelectorAll('[data-show-pw]').forEach(function (btn) {
        var input = document.getElementById(btn.getAttribute('data-show-pw'));
        if (!input) return;
        btn.addEventListener('click', function () {
            var show = input.type === 'password';
            input.type = show ? 'text' : 'password';
            btn.setAttribute('aria-pressed', show ? 'true' : 'false');
            btn.classList.toggle('active', show);
            btn.textContent = show ? 'Hide' : 'Show';
        });
    });

    // Live password checklist. data-pw-checklist="<input id>", items have data-criterion.
    var criteria = { len: /^.{8,}$/, upper: /[A-Z]/, digit: /\d/, symbol: /[^A-Za-z0-9]/ };
    document.querySelectorAll('[data-pw-checklist]').forEach(function (list) {
        var input = document.getElementById(list.getAttribute('data-pw-checklist'));
        if (!input) return;
        var items = {};
        list.querySelectorAll('[data-criterion]').forEach(function (li) {
            items[li.getAttribute('data-criterion')] = li;
        });
        function render() {
            for (var k in items) {
                var ok = criteria[k] && criteria[k].test(input.value);
                items[k].classList.toggle('ok', ok);
                items[k].setAttribute('aria-hidden', 'false');
            }
        }
        input.addEventListener('input', render);
        render();
    });

    // Confirm-password match. data-match="<first id>" data-match-with="<second id>" on a message element.
    document.querySelectorAll('[data-match]').forEach(function (el) {
        var first = document.getElementById(el.getAttribute('data-match'));
        var second = document.getElementById(el.getAttribute('data-match-with'));
        if (!first || !second) return;
        function render() {
            var ok = second.value.length > 0 && second.value === first.value;
            el.classList.toggle('ok', ok);
            el.textContent = second.value.length === 0 ? '' : (ok ? 'Passwords match' : 'Passwords do not match');
        }
        first.addEventListener('input', render);
        second.addEventListener('input', render);
    });

    // 2FA code: digits only, group "000 000", auto-submit when complete. data-digits
    document.querySelectorAll('[data-digits]').forEach(function (input) {
        input.addEventListener('input', function () {
            var digits = input.value.replace(/\D/g, '').slice(0, 6);
            input.value = digits.length > 3 ? digits.slice(0, 3) + ' ' + digits.slice(3) : digits;
            if (digits.length === 6 && input.form) input.form.requestSubmit();
        });
    });

    // Recovery code: 4x4 groups, paste-friendly. data-recovery
    document.querySelectorAll('[data-recovery]').forEach(function (input) {
        input.addEventListener('input', function () {
            var v = input.value.replace(/[^A-Za-z0-9]/g, '').slice(0, 16).toUpperCase();
            input.value = (v.match(/.{1,4}/g) || []).join('-');
        });
    });

    // Terms gate: submit button stays disabled until required checkbox is checked.
    // data-gate-checkbox="<checkbox id>", button id matches data-gate-checkbox value.
    document.querySelectorAll('[data-gate-checkbox]').forEach(function (cb) {
        var btn = document.getElementById(cb.getAttribute('data-gate-checkbox'));
        if (!btn) return;
        function render() { btn.disabled = !cb.checked; }
        cb.addEventListener('change', render);
        render();
    });
})();
