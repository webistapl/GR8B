/*
 * Przekazuje spółkę, w której otwarto stronę, w nagłówku X-Company dla niebezpiecznych żądań AJAX
 * na ten sam origin. Serwer porównuje ją z członkostwem; zmiana spółki w innej karcie nie zmienia
 * tego, co zapisuje ta karta. Wzorzec jak csrf.js (XMLHttpRequest i fetch).
 */
(function () {
    'use strict';
    var meta = document.querySelector('meta[name="company-context"]');
    if (!meta) { return; }
    var company = meta.getAttribute('content');
    var header = 'X-Company';
    var safeMethod = /^(GET|HEAD|OPTIONS|TRACE)$/i;

    function sameOrigin(url) {
        try { return new URL(url, document.baseURI).origin === window.location.origin; }
        catch (e) { return false; }
    }

    var open = XMLHttpRequest.prototype.open;
    var send = XMLHttpRequest.prototype.send;
    XMLHttpRequest.prototype.open = function (method, url) {
        this.__companyTarget = { method: String(method), url: String(url) };
        return open.apply(this, arguments);
    };
    XMLHttpRequest.prototype.send = function () {
        var t = this.__companyTarget;
        if (t && !safeMethod.test(t.method) && sameOrigin(t.url)) {
            this.setRequestHeader(header, company);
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
                headers.set(header, company);
                init.headers = headers;
            }
            return nativeFetch.call(this, input, init);
        };
    }
})();