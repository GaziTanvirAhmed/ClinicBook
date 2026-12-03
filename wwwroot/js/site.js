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
