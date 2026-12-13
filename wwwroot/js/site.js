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
    // Bonus (FAQ): while a student types the query title, matching FAQ answers are suggested under the field.
    // The text comes from our own server and is inserted with textContent, never as HTML.
    (function () {
        var input = document.querySelector('input[data-faq-url]');
        var box = document.getElementById('faq-suggestions');
        if (!input || !box) { return; }

        var url = input.getAttribute('data-faq-url');
        var timer = null;
        var lastText = '';

        function clearBox() {
            while (box.firstChild) { box.removeChild(box.firstChild); }
            box.classList.add('d-none');
        }

        function render(items) {
            clearBox();
            if (!items || !items.length) { return; }

            var head = document.createElement('div');
            head.className = 'faq-suggest-head';
            var icon = document.createElement('i');
            icon.className = 'bi bi-lightbulb me-1';
            head.appendChild(icon);
            head.appendChild(document.createTextNode('These answers may already solve your problem:'));
            box.appendChild(head);

            items.forEach(function (item) {
                var details = document.createElement('details');
                details.className = 'faq-suggest-item';
                var summary = document.createElement('summary');
                summary.textContent = item.question;
                var answer = document.createElement('p');
                answer.textContent = item.answer;
                details.appendChild(summary);
                details.appendChild(answer);
                box.appendChild(details);
            });
            box.classList.remove('d-none');
        }

        function search() {
            var text = input.value.trim();
            if (text.length < 3) { lastText = ''; clearBox(); return; }
            if (text === lastText) { return; }
            lastText = text;

            fetch(url + '?q=' + encodeURIComponent(text), { headers: { 'Accept': 'application/json' } })
                .then(function (response) { return response.ok ? response.json() : []; })
                .then(function (items) { if (input.value.trim() === text) { render(items); } })
                .catch(clearBox);
        }

        input.addEventListener('input', function () {
            clearTimeout(timer);
            timer = setTimeout(search, 350);
        });
        search();
    })();
})();
