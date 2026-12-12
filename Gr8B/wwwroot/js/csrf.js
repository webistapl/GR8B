/*
 * Transport tokenu antiforgery dla żądań AJAX. Ładowany w <head>, przed bibliotekami,
 * więc kolejność ładowania jQuery/axios/DataTables nie ma znaczenia: patchujemy XMLHttpRequest
 * (z niego korzystają jQuery, DataTables i axios) oraz fetch. Token trafia wyłącznie do
 * niebezpiecznych metod HTTP kierowanych na ten sam origin.
 */
(function () {
    'use strict';
    var tokenMeta = document.querySelector('meta[name="csrf-token"]');
    if (!tokenMeta) { return; }
    var headerMeta = document.querySelector('meta[name="csrf-header"]');
    var token = tokenMeta.getAttribute('content');
    var header = (headerMeta && headerMeta.getAttribute('content')) || 'RequestVerificationToken';
    var safeMethod = /^(GET|HEAD|OPTIONS|TRACE)$/i;

    function sameOrigin(url) {
        try { return new URL(url, document.baseURI).origin === window.location.origin; }
        catch (e) { return false; }
    }

    var open = XMLHttpRequest.prototype.open;
    var send = XMLHttpRequest.prototype.send;
    XMLHttpRequest.prototype.open = function (method, url) {
        this.__csrfTarget = { method: String(method), url: String(url) };
        return open.apply(this, arguments);
    };
    XMLHttpRequest.prototype.send = function () {
        var t = this.__csrfTarget;
        if (t && !safeMethod.test(t.method) && sameOrigin(t.url)) {
            this.setRequestHeader(header, token);
        }
        return send.apply(this, arguments);
    };

    if (window.fetch) {
        var nativeFetch = window.fetch;
        window.fetch = function (input, init) {
            var isRequest = typeof Request !== 'undefined' && input instanceof Request;
            var method = (init && init.method) || (isRequest && input.method) || 'GET';
            var url = isRequest ? input.url : String(input);
            if (!safeMethod.test(method) && sameOrigin(url)) {
                init = Object.assign({}, init);
                var headers = new Headers(init.headers || (isRequest ? input.headers : undefined));
                headers.set(header, token);
                init.headers = headers;
            }
            return nativeFetch.call(this, input, init);
        };
    }
})();