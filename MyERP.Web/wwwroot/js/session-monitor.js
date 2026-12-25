// Ends the page as soon as the server says this session is no longer valid
// (account deactivated by an administrator, or fixed access time expired).
//
// The server pushes SessionEnded over SignalR for instant sign-out. If the
// connection drops, the browser asks /Account/SessionStatus once: a 401 means
// the session really ended, while a 204 means it was only a network hiccup and
// the connection should be retried.
(function () {
    'use strict';

    var body = document.body;
    var hubUrl = body.getAttribute('data-session-hub-url');
    var statusUrl = body.getAttribute('data-session-status-url');
    var endedUrl = body.getAttribute('data-session-ended-url');

    var ended = false;

    function endSession() {
        if (ended) {
            return;
        }
        ended = true;
        window.location.assign(endedUrl);
    }

    function setConnectionState(state) {
        if (body) {
            body.setAttribute('data-session-hub-state', state);
        }
    }

    function checkStatus(then) {
        if (ended || !statusUrl) {
            return;
        }

        fetch(statusUrl, {
            method: 'GET',
            credentials: 'same-origin',
            cache: 'no-store',
            headers: { 'X-Requested-With': 'XMLHttpRequest' }
        })
            .then(function (res) {
                if (res.status === 401 || res.status === 403 || res.status === 404 || res.redirected) {
                    endSession();
                    return;
                }
                if (res.ok && then) {
                    then();
                }
            })
            .catch(function () { /* offline; the next connection attempt checks again */ });
    }

    function reconnectLater() {
        window.setTimeout(connect, 5000);
    }

    function connect() {
        if (ended || !hubUrl || !window.signalR) {
            return;
        }

        var connection = new window.signalR.HubConnectionBuilder()
            .withUrl(hubUrl, { withCredentials: true })
            .withAutomaticReconnect([0, 1000, 3000, 5000])
            .configureLogging(window.signalR.LogLevel.None)
            .build();

        setConnectionState('connecting');
        connection.on('SessionEnded', endSession);
        connection.onreconnecting(function () {
            setConnectionState('reconnecting');
        });
        connection.onreconnected(function () {
            setConnectionState('connected');
        });
        connection.onclose(function () {
            setConnectionState('closed');
            checkStatus(reconnectLater);
        });

        connection.start()
            .then(function () {
                setConnectionState('connected');
            })
            .catch(function () {
                setConnectionState('closed');
                checkStatus(reconnectLater);
            });
    }

    connect();

    // Returning to a tab after it was in the background catches up even if the
    // browser suspended the connection while hidden.
    document.addEventListener('visibilitychange', function () {
        if (!document.hidden) {
            checkStatus();
        }
    });
})();
