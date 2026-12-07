(function () {
    'use strict';

    // Success messages fade away on their own.
    document.querySelectorAll('.alert-auto').forEach(function (alertEl) {
        setTimeout(function () {
            if (window.bootstrap) { bootstrap.Alert.getOrCreateInstance(alertEl).close(); }
        }, 5000);
    });

    // Forms with data-confirm ask before they are submitted (delete, deactivate, close...).
    document.addEventListener('submit', function (e) {
        var message = e.target.getAttribute && e.target.getAttribute('data-confirm');
        if (message && !window.confirm(message)) {
            e.preventDefault();
        }
    });

    // A whole table row is clickable when it has data-href (links and buttons still work as normal).
    document.querySelectorAll('tr.row-link').forEach(function (row) {
        row.addEventListener('click', function (e) {
            if (e.target.closest('a, button, form, input, select')) { return; }
            window.location.href = row.getAttribute('data-href');
        });
    });

    // Number count-up on the dashboards.
    document.querySelectorAll('[data-count]').forEach(function (el) {
        var target = parseInt(el.getAttribute('data-count'), 10);
        if (isNaN(target) || target === 0) { return; }
        var start = null;
        var duration = 700;
        el.textContent = '0';
        function step(ts) {
            if (start === null) { start = ts; }
            var progress = Math.min((ts - start) / duration, 1);
            el.textContent = Math.round(target * (1 - Math.pow(1 - progress, 3)));
            if (progress < 1) { requestAnimationFrame(step); }
        }
        requestAnimationFrame(step);
    });

    // Live character counter for long text boxes: <textarea data-counter="#some-id">.
    document.querySelectorAll('textarea[data-counter]').forEach(function (area) {
        var output = document.querySelector(area.getAttribute('data-counter'));
        if (!output) { return; }
        var max = area.getAttribute('maxlength');
        function update() { output.textContent = area.value.length + (max ? ' / ' + max : ''); }
        area.addEventListener('input', update);
        update();
    });
})();
