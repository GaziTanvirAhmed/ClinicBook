// "Show" and "Hide" button next to a password box. The words come from the page,
// so they are in the language of the visitor.
document.querySelectorAll('[data-toggle-password]').forEach(function (button) {
    button.addEventListener('click', function () {
        var input = document.querySelector(button.getAttribute('data-toggle-password'));
        if (!input) return;
        var show = input.type === 'password';
        input.type = show ? 'text' : 'password';
        button.textContent = show ? (button.getAttribute('data-hide') || 'Hide') : (button.getAttribute('data-show') || 'Show');
        button.setAttribute('aria-pressed', show ? 'true' : 'false');
    });
});

// A form with data-confirm asks "are you sure?" before it is sent.
document.addEventListener('submit', function (event) {
    var message = event.target.getAttribute && event.target.getAttribute('data-confirm');
    if (message && !confirm(message)) event.preventDefault();
});

// Print button of the prescription page.
document.querySelectorAll('[data-print]').forEach(function (button) {
    button.addEventListener('click', function () { window.print(); });
});

// "Add another medicine" on the prescription form: copies the last line with the next number.
document.querySelectorAll('[data-rx-add]').forEach(function (button) {
    button.addEventListener('click', function () {
        var holder = document.querySelector('[data-rx-rows]');
        var rows = holder.querySelectorAll('[data-rx-row]');
        var max = parseInt(holder.getAttribute('data-max'), 10);
        if (rows.length >= max) return;
        var copy = rows[rows.length - 1].cloneNode(true);
        var next = rows.length;
        copy.querySelectorAll('input').forEach(function (input) {
            input.name = input.name.replace(/Items\[\d+\]/, 'Items[' + next + ']');
            input.value = '';
        });
        copy.querySelectorAll('.text-danger').forEach(function (span) { span.textContent = ''; });
        holder.appendChild(copy);
        if (rows.length + 1 >= max) button.remove();
    });
});
