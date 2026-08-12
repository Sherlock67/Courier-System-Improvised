// Site-wide client behaviour.

// ---------------------------------------------------------------------------
// Confirmation modal
// Replaces native confirm() dialogs. Any <form> or <a> carrying a `data-confirm`
// attribute pops the shared modal (#appConfirmModal); the action only proceeds
// when the user confirms.
//
//   data-confirm          (required) the message shown in the dialog body
//   data-confirm-title    optional heading (default "Are you sure?")
//   data-confirm-action   optional confirm-button label (default "Delete")
//   data-confirm-cancel   optional dismiss-button label (default "Cancel")
//   data-confirm-variant  "danger" (default) or "primary" — button + icon tone
// ---------------------------------------------------------------------------
(function () {
    var modal = document.getElementById('appConfirmModal');
    if (!modal) return;

    var titleEl = document.getElementById('appConfirmTitle');
    var textEl = document.getElementById('appConfirmText');
    var okBtn = document.getElementById('appConfirmOk');
    var cancelBtn = document.getElementById('appConfirmCancel');
    var iconEl = document.getElementById('appConfirmIcon');
    var pending = null;          // the form/link awaiting confirmation
    var lastFocus = null;

    function optsFrom(el) {
        return {
            message: el.getAttribute('data-confirm') || '',
            title: el.getAttribute('data-confirm-title') || 'Are you sure?',
            action: el.getAttribute('data-confirm-action') || 'Delete',
            cancel: el.getAttribute('data-confirm-cancel') || 'Cancel',
            variant: el.getAttribute('data-confirm-variant') || 'danger'
        };
    }

    function open(el) {
        var o = optsFrom(el);
        pending = el;
        lastFocus = document.activeElement;
        titleEl.textContent = o.title;
        textEl.textContent = o.message;
        okBtn.textContent = o.action;
        cancelBtn.textContent = o.cancel;
        var primary = o.variant === 'primary';
        okBtn.className = 'btn ' + (primary ? 'btn-primary' : 'btn-danger');
        iconEl.className = 'confirm-modal__icon' + (primary ? ' is-primary' : '');
        modal.classList.add('is-open');
        modal.setAttribute('aria-hidden', 'false');
        document.body.classList.add('confirm-open');
        okBtn.focus();
    }

    function close() {
        modal.classList.remove('is-open');
        modal.setAttribute('aria-hidden', 'true');
        document.body.classList.remove('confirm-open');
        pending = null;
        if (lastFocus && lastFocus.focus) lastFocus.focus();
    }

    // Confirm → carry out the original action.
    okBtn.addEventListener('click', function () {
        var el = pending;
        modal.classList.remove('is-open');
        modal.setAttribute('aria-hidden', 'true');
        document.body.classList.remove('confirm-open');
        pending = null;
        if (!el) return;
        if (el.tagName === 'FORM') {
            el.__confirmed = true;
            if (el.requestSubmit) el.requestSubmit(); else el.submit();
        } else if (el.tagName === 'A') {
            window.location.href = el.href;
        }
    });

    // Dismiss (backdrop, Cancel button) and Escape.
    modal.querySelectorAll('[data-confirm-dismiss]').forEach(function (el) {
        el.addEventListener('click', close);
    });
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape' && modal.classList.contains('is-open')) close();
    });

    // Intercept form submissions (capture phase so it runs before other handlers).
    document.addEventListener('submit', function (e) {
        var form = e.target;
        if (form && form.hasAttribute && form.hasAttribute('data-confirm') && !form.__confirmed) {
            e.preventDefault();
            open(form);
        }
    }, true);

    // Intercept link clicks.
    document.addEventListener('click', function (e) {
        var link = e.target.closest ? e.target.closest('a[data-confirm]') : null;
        if (link) {
            e.preventDefault();
            open(link);
        }
    });
})();

// ---------------------------------------------------------------------------
// Custom select dropdown
// Enhances every <select class="form-select"> with a styled button + menu so the
// open option list matches the app theme (the native list can't be styled). The
// real <select> is kept (hidden) so form submission, `name`/value, `onchange`
// handlers and validation all keep working.
// ---------------------------------------------------------------------------
(function () {
    var CHEVRON = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round"><path d="m6 9 6 6 6-6"/></svg>';
    var CHECK = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="3" stroke-linecap="round" stroke-linejoin="round"><polyline points="20 6 9 17 4 12"/></svg>';

    function enhance(select) {
        if (select.dataset.csDone || select.multiple || select.size > 1) return;
        select.dataset.csDone = '1';

        var shell = document.createElement('div');
        shell.className = 'select-shell';
        select.parentNode.insertBefore(shell, select);
        shell.appendChild(select);
        select.classList.add('cs-native');
        select.tabIndex = -1;

        var field = document.createElement('button');
        field.type = 'button';
        field.className = 'cs-field';
        field.setAttribute('aria-haspopup', 'listbox');
        field.setAttribute('aria-expanded', 'false');
        field.innerHTML = '<span class="cs-field__value"></span><span class="cs-field__chevron">' + CHEVRON + '</span>';
        shell.appendChild(field);

        var menu = document.createElement('div');
        menu.className = 'cs-menu';
        menu.setAttribute('role', 'listbox');
        shell.appendChild(menu);

        var valueEl = field.querySelector('.cs-field__value');
        var optionEls = [];
        var active = null;

        function render() {
            menu.innerHTML = '';
            optionEls = [];
            Array.prototype.forEach.call(select.options, function (opt, i) {
                var el = document.createElement('div');
                el.className = 'cs-option';
                el.setAttribute('role', 'option');
                el.dataset.index = i;
                if (opt.disabled) el.classList.add('is-disabled');
                el.innerHTML = '<span class="cs-option__label"></span><span class="cs-check">' + CHECK + '</span>';
                el.querySelector('.cs-option__label').textContent = opt.textContent;
                menu.appendChild(el);
                optionEls.push(el);
            });
            sync();
        }

        function sync() {
            var opt = select.options[select.selectedIndex];
            valueEl.textContent = opt ? opt.textContent : '';
            valueEl.classList.toggle('is-placeholder', !!opt && opt.value === '');
            optionEls.forEach(function (el) {
                el.classList.toggle('is-selected', +el.dataset.index === select.selectedIndex);
            });
        }

        function place() {
            var r = field.getBoundingClientRect();
            var below = window.innerHeight - r.bottom;
            menu.classList.toggle('drop-up', below < 260 && r.top > below);
        }

        function open() {
            closeOthers();
            shell.classList.add('is-open');
            field.setAttribute('aria-expanded', 'true');
            place();
            setActive(menu.querySelector('.is-selected') || firstEnabled());
        }
        function close() {
            shell.classList.remove('is-open');
            field.setAttribute('aria-expanded', 'false');
            clearActive();
        }
        function firstEnabled() {
            return optionEls.find(function (el) { return !el.classList.contains('is-disabled'); });
        }
        function setActive(el) {
            clearActive();
            if (el) { active = el; el.classList.add('is-active'); el.scrollIntoView({ block: 'nearest' }); }
        }
        function clearActive() { if (active) { active.classList.remove('is-active'); active = null; } }

        function choose(el) {
            if (!el || el.classList.contains('is-disabled')) return;
            var i = +el.dataset.index;
            if (select.selectedIndex !== i) {
                select.selectedIndex = i;
                select.dispatchEvent(new Event('change', { bubbles: true }));
            }
            sync();
            close();
            field.focus();
        }

        function move(dir) {
            var list = optionEls.filter(function (el) { return !el.classList.contains('is-disabled'); });
            if (!list.length) return;
            var idx = list.indexOf(active);
            idx = (idx + dir + list.length) % list.length;
            setActive(list[idx]);
        }

        field.addEventListener('click', function () {
            shell.classList.contains('is-open') ? close() : open();
        });
        menu.addEventListener('click', function (e) {
            var el = e.target.closest('.cs-option');
            if (el) choose(el);
        });
        field.addEventListener('keydown', function (e) {
            var isOpen = shell.classList.contains('is-open');
            if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
                e.preventDefault();
                if (!isOpen) { open(); return; }
                move(e.key === 'ArrowDown' ? 1 : -1);
            } else if (e.key === 'Enter' || e.key === ' ') {
                e.preventDefault();
                if (!isOpen) open(); else choose(active);
            } else if (e.key === 'Escape') {
                if (isOpen) { e.preventDefault(); close(); }
            } else if (e.key === 'Tab') {
                close();
            }
        });
        // Clicking a <label for="..."> focuses the native select — forward to our button.
        select.addEventListener('focus', function () { field.focus(); });
        // Keep the display in sync if other code changes the select.
        select.addEventListener('change', sync);

        render();
        select.__csClose = close;
    }

    function closeOthers() {
        document.querySelectorAll('.select-shell.is-open').forEach(function (s) {
            var native = s.querySelector('select');
            if (native && native.__csClose) native.__csClose();
        });
    }

    document.addEventListener('click', function (e) {
        document.querySelectorAll('.select-shell.is-open').forEach(function (s) {
            if (!s.contains(e.target)) {
                var native = s.querySelector('select');
                if (native && native.__csClose) native.__csClose();
            }
        });
    });

    document.querySelectorAll('select.form-select').forEach(enhance);
})();
