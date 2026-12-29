// Light / dark theme.
//
// Loaded synchronously in <head> (see _Layout / _AuthLayout) so the theme is applied
// before the first paint — no flash of the wrong theme on reload.
//
// Choice order: the user's saved choice, otherwise the OS setting. The toggle button is
// any element with [data-theme-toggle]; the active theme is the `data-theme` attribute
// on <html>, which css/theme.css keys off.
(function () {
    var KEY = 'courier-theme';
    var root = document.documentElement;
    var media = window.matchMedia ? window.matchMedia('(prefers-color-scheme: dark)') : null;

    function saved() {
        try {
            var v = localStorage.getItem(KEY);
            return v === 'dark' || v === 'light' ? v : null;
        } catch (e) { return null; } // storage blocked (private mode, etc.)
    }

    function systemTheme() { return media && media.matches ? 'dark' : 'light'; }
    function current() { return root.getAttribute('data-theme') === 'dark' ? 'dark' : 'light'; }

    function syncButtons() {
        var dark = current() === 'dark';
        var buttons = document.querySelectorAll('[data-theme-toggle]');
        for (var i = 0; i < buttons.length; i++) {
            var b = buttons[i];
            b.setAttribute('aria-pressed', dark ? 'true' : 'false');
            var label = dark ? 'Switch to light mode' : 'Switch to dark mode';
            b.setAttribute('aria-label', label);
            b.setAttribute('title', label);
        }
    }

    function apply(theme) {
        root.setAttribute('data-theme', theme);
        syncButtons();
    }

    // First paint: set immediately (this script runs in <head>).
    apply(saved() || systemTheme());

    // Follow the OS while the user hasn't made a choice of their own.
    function onSystemChange() { if (!saved()) apply(systemTheme()); }
    if (media) {
        if (media.addEventListener) media.addEventListener('change', onSystemChange);
        else if (media.addListener) media.addListener(onSystemChange); // older Safari
    }

    // Keep other open tabs in step with a choice made in this one.
    window.addEventListener('storage', function (e) {
        if (e.key === KEY) apply(saved() || systemTheme());
    });

    // Toggle buttons exist only after parse, so delegate from the document.
    document.addEventListener('click', function (e) {
        var btn = e.target.closest ? e.target.closest('[data-theme-toggle]') : null;
        if (!btn) return;

        var next = current() === 'dark' ? 'light' : 'dark';
        try { localStorage.setItem(KEY, next); } catch (err) { /* choice just won't persist */ }

        // brief cross-fade, removed again so it never affects normal interactions
        root.classList.add('theme-animating');
        apply(next);
        window.setTimeout(function () { root.classList.remove('theme-animating'); }, 300);
    });

    document.addEventListener('DOMContentLoaded', syncButtons);
})();
