// Automatic sign-out after a period of inactivity.
//
// The layout only loads this for a signed-in user, and passes the limit
// in <body data-idle-seconds>. Three jobs:
//   1. Track real activity (mouse, keyboard, touch, scroll) — across ALL
//      open tabs, so working in one tab doesn't get you signed out of
//      another.
//   2. While the user is active, ping the server now and then so the
//      server-side session (a cookie) doesn't lapse under someone who is
//      typing or reading without making requests.
//   3. Warn shortly before the limit, then sign out.
// The server-side cookie is only the backstop for a browser that has gone
// away; this script is what enforces the exact limit.
(function () {
    'use strict';

    var body = document.body;
    var idleSeconds = parseInt(body.getAttribute('data-idle-seconds'), 10) || 0;
    if (idleSeconds <= 0) {
        return;
    }

    var keepAliveUrl = body.getAttribute('data-keepalive-url');
    var timeoutUrl = body.getAttribute('data-timeout-url');

    var idleMs = idleSeconds * 1000;
    var warnMs = Math.min(30000, Math.floor(idleMs / 3)); // warn for the last 30s (or a third of a short limit)
    var pingEveryMs = 30000;                              // never ping the server more often than this
    var storageKey = 'erp.lastActivity';

    var lastActivity = Date.now();
    var lastPing = Date.now();
    var warningShown = false;
    var finished = false;

    var modalEl = document.getElementById('idleModal');
    var countdownEl = document.getElementById('idleCountdown');
    var modal = null;

    function getModal() {
        if (!modal && modalEl && window.bootstrap) {
            modal = window.bootstrap.Modal.getOrCreateInstance(modalEl);
        }
        return modal;
    }

    // ---- shared activity clock (all tabs of this browser) ----------------

    function writeShared(time) {
        try { window.localStorage.setItem(storageKey, String(time)); } catch (e) { /* storage blocked: this tab just tracks itself */ }
    }

    function readShared() {
        try { return parseInt(window.localStorage.getItem(storageKey), 10) || 0; } catch (e) { return 0; }
    }

    // ---- server keep-alive --------------------------------------------------

    function ping() {
        lastPing = Date.now();
        fetch(keepAliveUrl, {
            method: 'GET',
            credentials: 'same-origin',
            cache: 'no-store',
            // Makes an expired session answer 401 instead of redirecting to the login page.
            headers: { 'X-Requested-With': 'XMLHttpRequest' }
        })
            .then(function (res) {
                if (res.status === 401 || res.redirected) {
                    signOut();
                }
            })
            .catch(function () { /* offline or a server hiccup — the idle timer still protects the session */ });
    }

    // ---- activity ---------------------------------------------------------------

    function markActivity() {
        // While the warning is up, only its buttons count — otherwise nudging
        // the mouse would quietly cancel it.
        if (finished || warningShown) {
            return;
        }

        var now = Date.now();
        if (now - lastActivity < 1000) {
            return; // throttle: no need for finer than a second
        }

        lastActivity = now;
        writeShared(now);

        if (now - lastPing >= pingEveryMs) {
            ping();
        }
    }

    ['mousemove', 'mousedown', 'keydown', 'scroll', 'wheel', 'touchstart'].forEach(function (name) {
        document.addEventListener(name, markActivity, { passive: true, capture: true });
    });

    // ---- warning + sign-out ------------------------------------------------

    function showWarning(secondsLeft) {
        if (countdownEl) {
            countdownEl.textContent = String(secondsLeft);
        }

        if (!warningShown) {
            warningShown = true;
            var m = getModal();
            if (m) { m.show(); }
        }
    }

    function hideWarning() {
        if (!warningShown) {
            return;
        }

        warningShown = false;
        var m = getModal();
        if (m) { m.hide(); }
    }

    function signOut() {
        if (finished) {
            return;
        }

        finished = true;
        window.location.href = timeoutUrl;
    }

    function staySignedIn() {
        var now = Date.now();
        lastActivity = now;
        writeShared(now);
        hideWarning();
        ping();
    }

    var stayBtn = document.getElementById('idleStay');
    var outBtn = document.getElementById('idleSignOut');
    if (stayBtn) { stayBtn.addEventListener('click', staySignedIn); }
    if (outBtn) { outBtn.addEventListener('click', signOut); }

    // Once a second. Because it compares against the clock rather than counting
    // ticks, a laptop waking from sleep after an hour signs out immediately.
    writeShared(lastActivity);
    window.setInterval(function () {
        if (finished) {
            return;
        }

        var last = Math.max(lastActivity, readShared());
        var idleFor = Date.now() - last;

        if (idleFor >= idleMs) {
            signOut();
            return;
        }

        var remaining = idleMs - idleFor;
        if (remaining <= warnMs) {
            showWarning(Math.ceil(remaining / 1000));
        } else if (warningShown) {
            hideWarning(); // activity in another tab extended the session
        }
    }, 1000);
})();
