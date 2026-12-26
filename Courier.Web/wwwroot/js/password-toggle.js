// Adds a show/hide (eye) toggle button to every password input on the page.
// Works with both Bootstrap floating-label fields (.form-floating) and plain
// .form-control inputs. Self-contained: injects its own styles so it can be
// dropped into any layout.
(function () {
    "use strict";

    var STYLE_ID = "pw-toggle-styles";

    var EYE = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M1 12s4-7 11-7 11 7 11 7-4 7-11 7-11-7-11-7z"/><circle cx="12" cy="12" r="3"/></svg>';
    var EYE_OFF = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M17.94 17.94A10.07 10.07 0 0 1 12 20c-7 0-11-8-11-8a18.45 18.45 0 0 1 5.06-5.94M9.9 4.24A9.12 9.12 0 0 1 12 4c7 0 11 8 11 8a18.5 18.5 0 0 1-2.16 3.19m-6.72-1.07a3 3 0 1 1-4.24-4.24"/><line x1="1" y1="1" x2="23" y2="23"/></svg>';

    function injectStyles() {
        if (document.getElementById(STYLE_ID)) return;
        var css =
            ".pw-wrap{position:relative;display:block}" +
            ".pw-toggle{position:absolute;top:50%;right:.6rem;transform:translateY(-50%);" +
            "display:inline-flex;align-items:center;justify-content:center;width:2rem;height:2rem;" +
            "padding:0;margin:0;border:0;background:transparent;color:#6c757d;cursor:pointer;" +
            "border-radius:.25rem;z-index:5;line-height:0}" +
            ".pw-toggle:hover{color:#212529}" +
            ".pw-toggle:focus-visible{outline:2px solid #86b7fe;outline-offset:1px}" +
            ".pw-toggle svg{width:1.15rem;height:1.15rem}" +
            "input.pw-has-toggle{padding-right:2.75rem!important}";
        var style = document.createElement("style");
        style.id = STYLE_ID;
        style.textContent = css;
        document.head.appendChild(style);
    }

    function makeButton() {
        var btn = document.createElement("button");
        btn.type = "button"; // never submit the form
        btn.className = "pw-toggle";
        btn.tabIndex = 0;
        btn.setAttribute("aria-label", "Show password");
        btn.setAttribute("aria-pressed", "false");
        btn.innerHTML = EYE;
        return btn;
    }

    function attach(input) {
        if (input.dataset.pwToggle === "1") return;
        input.dataset.pwToggle = "1";

        var btn = makeButton();

        // Place the button in a positioned container. Floating-label fields are
        // already position:relative, so append there; otherwise wrap the input.
        var floating = input.closest(".form-floating");
        if (floating) {
            floating.appendChild(btn);
        } else {
            var wrap = document.createElement("span");
            wrap.className = "pw-wrap";
            input.parentNode.insertBefore(wrap, input);
            wrap.appendChild(input);
            wrap.appendChild(btn);
        }
        input.classList.add("pw-has-toggle");

        btn.addEventListener("click", function () {
            var show = input.type === "password";
            input.type = show ? "text" : "password";
            btn.innerHTML = show ? EYE_OFF : EYE;
            btn.setAttribute("aria-label", show ? "Hide password" : "Show password");
            btn.setAttribute("aria-pressed", show ? "true" : "false");
            input.focus();
        });
    }

    function init() {
        injectStyles();
        var inputs = document.querySelectorAll('input[type="password"]');
        for (var i = 0; i < inputs.length; i++) attach(inputs[i]);
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", init);
    } else {
        init();
    }
})();
