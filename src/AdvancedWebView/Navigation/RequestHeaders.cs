namespace Mafesoft.Maui.Controls
{
    /// <summary>
    /// Headers given to <c>LoadUrl</c> / <c>PostUrlAsync</c> and the only origin they may be sent to: the origin
    /// (scheme, host and port) of the URL they were given with. A redirect to another origin, https to http included,
    /// must not carry them (#60).
    /// </summary>
    internal sealed class RequestHeaderScope
    {
        public RequestHeaderScope(string url, IReadOnlyDictionary<string, string> headers)
        {
            Url = url;
            Origin = GetOrigin(url);
            Headers = headers;
        }

        /// <summary>The URL the headers were given with.</summary>
        public string Url { get; }

        /// <summary><c>scheme://host:port</c> in lower case, or null when the URL is not http(s): then no URL is allowed.</summary>
        public string? Origin { get; }

        public IReadOnlyDictionary<string, string> Headers { get; }

        /// <summary>Whether the headers may be sent to <paramref name="url"/>.</summary>
        public bool IsAllowed(string? url) => Origin is not null && GetOrigin(url) == Origin;

        /// <summary>Whether this scope sent a header with this name and value.</summary>
        public bool Owns(string name, string? value) =>
            Headers.TryGetValue(name, out var own) && string.Equals(own, value, StringComparison.Ordinal);

        /// <summary>Whether <paramref name="a"/> and <paramref name="b"/> are the same request URL (the fragment aside).</summary>
        public static bool IsSameRequestUrl(string? a, string? b) =>
            Uri.TryCreate(a, UriKind.Absolute, out var left) &&
            Uri.TryCreate(b, UriKind.Absolute, out var right) &&
            string.Equals(
                left.GetComponents(UriComponents.HttpRequestUrl, UriFormat.UriEscaped),
                right.GetComponents(UriComponents.HttpRequestUrl, UriFormat.UriEscaped),
                StringComparison.Ordinal);

        /// <summary>The origin of an http(s) URL as <c>scheme://host:port</c> in lower case; null for anything else.</summary>
        public static string? GetOrigin(string? url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || uri.Host.Length == 0)
                return null;
            return $"{uri.Scheme}://{uri.IdnHost.ToLowerInvariant()}:{uri.Port}";
        }
    }

    /// <summary>
    /// What a web view did with <c>LoadUrl</c> headers: every scope it sent (to recognize those headers on a later
    /// request, such as a redirect, a reload or a back navigation) and the scope of the current page (for <c>Reload()</c>).
    /// </summary>
    internal sealed class RequestHeaderState
    {
        const int MaxScopes = 16;

        readonly List<RequestHeaderScope> scopes = [];
        RequestHeaderScope? pending;
        bool pendingIsPost;
        RequestHeaderScope? current;
        bool otherNavigation;

        // #87: the pending scope belongs to one engine navigation. Until the engine sends its request, a cancelled or
        // replaced load leaves nothing behind: its headers went nowhere, so they authorize nothing.
        bool pendingSent;

        // Windows: the navigation that carries the pending scope, and the URL of its next document request.
        ulong? pendingNavigationId;
        string? pendingRequestUrl;

        /// <summary>A <c>LoadUrl</c> / <c>PostUrlAsync</c> request is about to be loaded.</summary>
        public void BeginRequest(string url, IReadOnlyDictionary<string, string> headers, bool isPost)
        {
            DiscardPending();
            otherNavigation = false;
            retryUrl = null;
            pendingIsPost = isPost;
            if (headers.Count == 0)
                return;

            var scope = new RequestHeaderScope(url, headers);
            scopes.Add(scope);
            if (scopes.Count > MaxScopes)
                scopes.RemoveAt(0);

            pending = scope;
        }

        /// <summary>A link or a script started a navigation (not LoadUrl, reload or back): its redirects are not ours.</summary>
        public void BeginOtherNavigation()
        {
            DiscardPending();
            otherNavigation = true;
        }

        /// <summary>
        /// The pending request will not be committed (cancelled, failed or replaced by another navigation). Its scope is
        /// forgotten when the engine never sent it.
        /// </summary>
        public void DiscardPending()
        {
            if (pending is { } scope && !pendingSent)
                scopes.Remove(scope);

            ClearPending();
        }

        void ClearPending()
        {
            pending = null;
            pendingSent = false;
            pendingNavigationId = null;
            pendingRequestUrl = null;
        }

        /// <summary>A new top-level document was committed (after any redirect).</summary>
        public void OnCommitted(string? url)
        {
            // A POST is not sent again by Reload(): the native reload handles it (and asks before resending a form).
            current = pending is { } scope && !pendingIsPost && scope.IsAllowed(url) ? scope : null;
            ClearPending();
            otherNavigation = false;
            retryInterruptPending = false;
        }

        /// <summary>
        /// Windows: the document of engine navigation <paramref name="navigationId"/> was committed. Only the navigation
        /// that carries the pending headers makes them those of the current page.
        /// </summary>
        public void OnCommitted(string? url, ulong navigationId)
        {
            if (pendingNavigationId != navigationId)
                DiscardPending();

            OnCommitted(url);
        }

        /// <summary>
        /// iOS / Mac Catalyst: the pending scope when <paramref name="requestHeaders"/>, those of a top-level request,
        /// carry its headers. The request is then the LoadUrl request or one of its redirects: a link or a script
        /// carries none. Null otherwise.
        /// </summary>
        public RequestHeaderScope? FindPendingRequest(IEnumerable<KeyValuePair<string, string>> requestHeaders)
        {
            if (pending is not { } scope)
                return null;

            foreach (var (name, value) in requestHeaders)
            {
                if (scope.Owns(name, value))
                    return scope;
            }

            return null;
        }

        /// <summary>
        /// iOS / Mac Catalyst: the engine decided on a top-level request. A request of the pending navigation is kept
        /// when sent and discarded when cancelled; any other navigation that goes ahead replaces it.
        /// </summary>
        public void OnTopLevelRequestDecided(RequestHeaderScope? scope, bool cancelled)
        {
            if (scope is null)
            {
                if (!cancelled)
                    BeginOtherNavigation();
                return;
            }

            if (!ReferenceEquals(scope, pending))
                return;

            if (cancelled)
                DiscardPending();
            else
                pendingSent = true;
        }

        /// <summary>
        /// Windows: the engine starts navigation <paramref name="navigationId"/>, or its redirect to <paramref name="url"/>.
        /// The first one to the URL of the pending request carries its headers; any other one replaces it. A cancelled
        /// one is not loaded.
        /// </summary>
        public void OnNavigationStarting(ulong navigationId, string? url, bool isRedirect, bool cancelled)
        {
            if (pending is not { } scope)
                return;

            var ours = pendingNavigationId is { } id
                ? id == navigationId
                : !isRedirect && RequestHeaderScope.IsSameRequestUrl(scope.Url, url);

            if (!ours)
            {
                if (!cancelled)
                    BeginOtherNavigation();
                return;
            }

            if (cancelled)
            {
                DiscardPending();
                return;
            }

            pendingNavigationId = navigationId;
            pendingRequestUrl = url;
        }

        /// <summary>Windows: navigation <paramref name="navigationId"/> ended. If it carried the headers and was not committed, they are dropped.</summary>
        public void OnNavigationCompleted(ulong navigationId)
        {
            if (pendingNavigationId == navigationId)
                DiscardPending();
        }

        // #83: a request cancelled because it carried headers to another origin, and loaded again without them
        // (iOS / Mac Catalyst). Navigating was already raised for its URL, and the cancelled request is not a failure.
        string? retryUrl;
        bool retryInterruptPending;

        /// <summary>The request for <paramref name="url"/> was cancelled and is loaded again without the leaked headers.</summary>
        public void BeginRetry(string? url)
        {
            retryUrl = url;
            retryInterruptPending = true;
        }

        /// <summary>
        /// Whether the next top-level request, for <paramref name="url"/>, is the retry started by <see cref="BeginRetry"/>.
        /// Answers once: the next request after it is a new navigation.
        /// </summary>
        public bool TryConsumeRetry(string? url)
        {
            if (retryUrl is not { } expected)
                return false;

            retryUrl = null;
            return string.Equals(expected, url, StringComparison.Ordinal);
        }

        /// <summary>
        /// Whether a provisional failure reports the request cancelled by <see cref="BeginRetry"/>: "frame load interrupted"
        /// (WebKitErrorDomain 102) or cancelled (NSURLErrorDomain -999), before the next page is committed. Answers once.
        /// </summary>
        public bool IsRetryInterruption(string? domain, long code)
        {
            if (!retryInterruptPending)
                return false;

            var interrupted = (domain == "WebKitErrorDomain" && code == 102) || (domain == "NSURLErrorDomain" && code == -999);
            if (interrupted)
                retryInterruptPending = false;

            return interrupted;
        }

        /// <summary>
        /// The headers to add to the document request for <paramref name="url"/> of the LoadUrl navigation, as announced
        /// by <see cref="OnNavigationStarting"/> (same-origin redirects included); null for any other request. Each request
        /// gets them once: an iframe of the page still shown, on the same origin, makes document requests too. For
        /// engines where the app adds the headers to each request itself (Windows).
        /// </summary>
        public IReadOnlyDictionary<string, string>? GetPendingHeaders(string? url)
        {
            if (pending is not { } scope || pendingNavigationId is null ||
                !RequestHeaderScope.IsSameRequestUrl(pendingRequestUrl, url) || !scope.IsAllowed(url))
                return null;

            pendingRequestUrl = null;
            pendingSent = true;
            return scope.Headers;
        }

        /// <summary>
        /// Whether a top-level redirect to <paramref name="url"/> must be loaded again without headers. For engines that
        /// do not expose the headers of the redirected request (Android): it applies to the LoadUrl navigation, and to the
        /// reload or back navigation of a page loaded with headers, not to links.
        /// </summary>
        public bool MustDropOnRedirect(string? url) =>
            !otherNavigation && (pending ?? current) is { } scope && !scope.IsAllowed(url);

        /// <summary>
        /// The names of the headers in <paramref name="requestHeaders"/> that a scope sent and that must not go to
        /// <paramref name="url"/>. A header also given with the same value for the origin of <paramref name="url"/> is kept.
        /// </summary>
        public IReadOnlyList<string> FindLeakedHeaders(string? url, IEnumerable<KeyValuePair<string, string>> requestHeaders)
        {
            List<string>? leaked = null;
            if (scopes.Count == 0)
                return [];

            // #87: a request of the LoadUrl navigation in progress (or one of its redirects): its own scope decides,
            // not the scope of another load that used the same header.
            var owner = pendingSent ? FindPendingRequest(requestHeaders) : null;

            foreach (var (name, value) in requestHeaders)
            {
                if (owner is not null && owner.Owns(name, value))
                {
                    if (!owner.IsAllowed(url))
                        (leaked ??= []).Add(name);
                    continue;
                }

                var sentElsewhere = false;
                var allowedHere = false;
                foreach (var scope in scopes)
                {
                    if (!scope.Owns(name, value))
                        continue;
                    if (scope.IsAllowed(url))
                        allowedHere = true;
                    else
                        sentElsewhere = true;
                }

                if (sentElsewhere && !allowedHere)
                    (leaked ??= []).Add(name);
            }

            return leaked ?? (IReadOnlyList<string>)[];
        }

        /// <summary>
        /// The headers <c>Reload()</c> sends again for <paramref name="pageUrl"/>: those of the current page when it was
        /// loaded by <c>LoadUrl</c> and is still on their origin; otherwise null (native reload).
        /// </summary>
        public IReadOnlyDictionary<string, string>? GetReloadHeaders(string? pageUrl) =>
            current is { } scope && scope.IsAllowed(pageUrl) ? scope.Headers : null;
    }
}
