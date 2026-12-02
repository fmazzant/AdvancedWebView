# Changelog

All notable changes to `Mafesoft.Maui.AdvancedWebView` are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.7.1] - 2026-12-02

### Fixed

- `LoadUrl` / `PostUrlAsync` headers now belong to the navigation that carries them. Before, a load that was cancelled
  in `Navigating`, opened as an external link, failed or was replaced by another navigation could give its headers to
  the next navigation to the same origin ([#87](https://github.com/fmazzant/AdvancedWebView/issues/87)):
  - Windows: a link or a same-origin iframe of the page still shown no longer gets them, and `Reload()` no longer sends
    them to that page. A load that waited for WebView2 to start no longer takes the headers of a newer load.
  - iOS / Mac Catalyst: a cancelled load no longer lets a redirect carry the same headers to its origin, and `Reload()`
    no longer sends them to a page reached by a link.

### Notes

- Windows: an iframe that requests exactly the URL of the navigation in progress, before the navigation's own request,
  could still get the headers. WebView2 does not tell the frames apart.

## [1.7.0] - 2026-12-01

### Added

- `ClientCertificateRequested` event: open pages of servers that require a client certificate (mutual TLS). The
  handler sets `Certificate` (an `X509Certificate2` with its private key, plus optional `IntermediateCertificates`),
  or leaves it null to continue without one; `GetDeferral()` allows loading it asynchronously. The event gives the
  `Host`, the `Port` and the `AcceptableIssuers`; on Windows `AvailableCertificates` lists the store certificates the
  server accepts. Without a handler the platform default applies.
  ([#58](https://github.com/fmazzant/AdvancedWebView/issues/58))
- Find in page: `FindAsync(text, caseSensitive)` highlights the matches, scrolls to the first one and returns the
  count; `FindNext`, `FindPrevious` and `ClearFind` move between them and end the search; `FindResultsUpdated`
  reports the active match (from 0) and the count. ([#27](https://github.com/fmazzant/AdvancedWebView/issues/27))
- Sample app: find bar, and a page that loads a URL with `LoadUrl` headers.

### Fixed

- iOS / Mac Catalyst: when a `LoadUrl` navigation is redirected to another origin, `Navigating` is no longer raised a
  second time for the same URL, and the request cancelled to remove the headers is no longer reported as a failure
  (`Navigated` with `Failure`, `NavigationFailed` with `Cancelled`).
  ([#83](https://github.com/fmazzant/AdvancedWebView/issues/83))

### Changed

- NuGet publishing also creates the GitHub Release of the tag, with the packages attached and the notes of this file.
- CI: the Windows job builds the sample for its Windows target framework only.

### Notes

- Android: find in page is always case-insensitive (`caseSensitive` is ignored).
- iOS / Mac Catalyst: the search runs in the page, covers the main frame only (no iframes) and a match cannot span two
  elements. Every match is highlighted from iOS 17.2; earlier, only the active match is shown, as the selection.
- Windows: find in page needs a recent WebView2 Runtime; with an older one `FindAsync` returns 0 and logs a warning.

## [1.6.0] - 2026-11-14

### Added

- `CustomSchemes` and the `WebResourceRequested` event: serve pages and files from the app with a custom scheme
  (for example `app://localhost/index.html`), or block, replace or let through the requests of the web view. The
  handler sets `e.Response` (stream + content type, or a status code such as 403/404), leaves it null to let the web
  view load the request, or takes a deferral (`e.GetDeferral()`) for asynchronous work. Android and Windows intercept
  http/https too; iOS / Mac Catalyst only custom schemes. Pages of a custom scheme can use the bridge, and origin rules
  such as `app://localhost` work in `AllowedOrigins`. ([#55](https://github.com/fmazzant/AdvancedWebView/issues/55))
- `JavaScriptDialogRequested` event: show `alert`, `confirm`, `prompt` and `beforeunload` with the app's own UI and
  return the result to the page (`Result`, `Text`, `GetDeferral()`). Without a handler the platform dialogs are
  shown as before. `beforeunload` is supported on Android and Windows only.
  ([#56](https://github.com/fmazzant/AdvancedWebView/issues/56))
- `ContextMenuEnabled` (default `true`) and the `ContextMenuRequested` event: turn the context menu off or replace it
  with the app's own menu, with the kind of element (`Page`, `Link`, `Image`, `Text`, `Media`), the link and image
  URLs, the selected text and the position. Image URL: Android and Windows; selected text and position: Windows only.
  ([#57](https://github.com/fmazzant/AdvancedWebView/issues/57))
- Sample app: **app://** page, "Dialogs in app", "Context menu" and "App menu" switches.

### Changed

- CI and CodeQL run on the `release/*` and `release-candidate/*` branches too, not only on `main`.

### Notes

- Windows: every `AdvancedWebView` of an app must use the same `CustomSchemes` (WebView2 shares one browser process
  per set of environment options).
- Android: a custom-scheme page cannot `fetch()` its own scheme; `<script>`, `<link>`, `<img>` and links work.
- Android: with `ContextMenuEnabled = false` a long press no longer starts text selection, except in text fields.

## [1.5.1] - 2026-11-14

No changes to the library code: same features as 1.5.0.

### Added

- **TypeScript typings for the JS bridge:** `typescript/advancedwebview.d.ts` declares `window.AdvancedWebView` (`ready`, `postMessage`, `invoke<T>`, `addEventListener` / `removeEventListener`, `retry`, the error type and codes of a rejected `invoke`) and the `advancedwebviewready` event. The README explains how to use them in a web project ([#28](https://github.com/fmazzant/AdvancedWebView/issues/28)).

### Changed

- NuGet publishing uses Trusted Publishing instead of an API key ([#68](https://github.com/fmazzant/AdvancedWebView/issues/68)).
- README badges and workflow names aligned with the other Mafesoft packages ([#69](https://github.com/fmazzant/AdvancedWebView/issues/69)).
- README: Support section with a PayPal donation link.

## [1.5.0] - 2026-11-11

### Added

- **`WebProcessTerminated`:** the control recovers when the process that renders the page crashes or is ended by the system, and loads the page again by default (`Reload`). Before, Android ended the whole app and iOS left a blank page. On Android and when the WebView2 browser process ends, the native web view is replaced with a new one ([#53](https://github.com/fmazzant/AdvancedWebView/issues/53)).
- **`HttpAuthenticationRequested`:** pages protected by HTTP authentication (Basic, Digest, NTLM, Negotiate) can be opened with the app's credentials, also after an `await` (`GetDeferral`). `PreviousFailureCount` lets the app stop after wrong credentials. Without a handler nothing changes ([#54](https://github.com/fmazzant/AdvancedWebView/issues/54)).

### Changed

- **`LoadUrl` / `PostUrlAsync` headers go only to the origin of the URL** (scheme, host and port), on every platform ([#60](https://github.com/fmazzant/AdvancedWebView/issues/60)). Before, a redirect to another site received them too, `Authorization` included (Android, Windows; iOS removed only `Authorization`). Redirects to the same origin keep them. On Android this needs Android 7 (API 24) or later.
- **`Reload()` sends the headers again** while the page loaded by `LoadUrl` is on their origin, on every platform. Before, Windows dropped them on the first page of the web view and Android after a redirect. The request is sent again and the history does not change.
- **Windows:** back and forward navigation no longer send the headers again: the library now adds them to the requests itself instead of giving them to WebView2.

## [1.4.0.1] - 2026-11-08

### Added

- **PDF and printing:** `ExportPdfAsync(WebPdfOptions)` exports the page as a PDF split into pages (paper size, orientation, margin), without UI. `PrintAsync(jobName)` opens the system print dialog. Both work on every platform ([#26](https://github.com/fmazzant/AdvancedWebView/issues/26)).
- NuGet package icon ([#50](https://github.com/fmazzant/AdvancedWebView/issues/50)).
- README: a table that compares AdvancedWebView with the MAUI `WebView`.

### Changed

- **Android:** the minimum version is now Android 6.0 (API 23); it was Android 5.0 (API 21).

### Fixed

- Sample app: the script of the local test page stopped at its first line in Chromium web views (a global `status` variable is `window.status`), so its buttons did nothing.

## [1.4.0] - 2026-11-05

The platforms release.

### Added

- **Mac Catalyst:** the library now targets `net10.0-maccatalyst` (Mac Catalyst 15 or later). It shares the iOS `WKWebView` implementation, so the iOS features work on the Mac. The README lists the App Sandbox entitlements the web view needs, and the sample app runs on the Mac.
- **Windows (WebView2):** the library now targets `net10.0-windows10.0.19041.0` (Windows 10 1809 or later). The bridge (iframes included), user scripts and styles, page state, new windows, external links, load failures and the error page, certificate errors, `LoadUrl` with headers and `PostUrlAsync`, downloads, permissions, fullscreen, `IsInspectable` (Edge DevTools), display options, cookies and `ClearWebsiteDataAsync` work on Windows. The README lists the differences. The Windows target builds on Windows only.
- **Screenshots:** `CaptureAsync()` and `CaptureAsync(WebCaptureArea)` capture the part of the page on screen (`Viewport`) or the whole page (`FullPage`) as MAUI's `IScreenshotResult` (PNG or JPEG), on every platform. Android needs `AdvancedWebView.EnableFullPageCapture()` for full pages.

## [1.3.0] - 2026-11-04

The platform capabilities release.

### Added

- **`IsInspectable`:** debug the page with Chrome DevTools (Android) or the Safari Web Inspector (iOS 16.4 or later).
- **Fullscreen:** `FullscreenEnabled`, `IsFullscreen` and the `FullscreenChanged` event. Android: the back button leaves fullscreen. iOS 16.4 or later: the HTML fullscreen API (`element.requestFullscreen`) is enabled.
- **File upload (Android):** `<input type="file" multiple>` returns every chosen file, and `capture` opens the camera (MAUI `FilePicker` and `MediaPicker`). `FileChooserRequested` lets the app show its own picker.
- **Web permissions:** `PermissionRequestBehavior` (`AskUser`, `Grant`, `Deny`) and the `PermissionRequested` event (`Origin`, `Permissions`, `Decision`, `GetDeferral()`) for the camera, the microphone and (Android) the location. Before, Android always refused them.
- **Downloads:** `DownloadBehavior` (`Event`, `SystemDownloadManager` on Android, `Ignore`) and the `DownloadRequested` event (`Url`, `SuggestedFileName`, `MimeType`, `ContentLength`, `Cancel`, `SaveToAsync(path, progress)`). Files are downloaded with the web view's cookies and user agent; `blob:` and `data:` URLs are supported.
- **Display options:** `ZoomEnabled`, `TextZoom`, `IsTransparent`, `TextSelectionEnabled`, `LinkPreviewEnabled` (iOS), `PreferredColorScheme` (iOS) and `AlgorithmicDarkening` (Android). Pull to refresh is documented with MAUI's `RefreshView`.
- **Cookies and website data:** `CookieManager` (`GetCookiesAsync`, `SetCookieAsync`, `DeleteCookiesAsync`, `ClearAllAsync`, `CopyToAsync` to share the web session with `HttpClient`) and `ClearWebsiteDataAsync(WebsiteDataTypes)`.

### Changed

- Android: pinch zoom is now on by default (`ZoomEnabled = true`), without the on-screen zoom buttons. Set `ZoomEnabled = false` for the previous behavior.

## [1.2.0] - 2026-11-04

The navigation release.

### Added

- **Page state as bindable properties:** `Progress` (0 to 1), `IsLoading`, `Title` and `CurrentUrl`, read-only. `Title` and `CurrentUrl` also follow `document.title` changes and `history.pushState`.
- **New windows:** `NewWindowBehavior` (`OpenInSameView`, `OpenInBrowser`, `Cancel`) and the `NewWindowRequested` event (`Url`, `IsUserGesture`, `Action`) for links with `target="_blank"` and `window.open`. Before, Android loaded them in the same view and iOS ignored `window.open`.
- **External links:** `ExternalSchemes` (default `tel`, `mailto`, `sms`, `geo`, `maps`, `whatsapp`, `intent`, `market`, `itms-apps`) are handed to the system instead of showing an error page; `InternalHosts` sends other web sites to the system browser; the `ExternalLinkOpening` event (`Url`, `Reason`, `Cancel`) lets the app handle them. Android `intent://` URLs are supported, with `browser_fallback_url`.
- **Load failures:** the `NavigationFailed` event (`Url`, `Error`, `HttpStatusCode`, `Description`, `ShowErrorPage`) with a normalized `WebNavigationError` (`NoInternet`, `Timeout`, `HostNotFound`, `SslError`, `HttpError`, `Cancelled`, `Unknown`), for network errors and HTTP 4xx/5xx of the top-level page.
- **Custom error page:** `ErrorPageHtml` with `{{url}}`, `{{description}}`, `{{error}}` and `{{statusCode}}` placeholders, and `AdvancedWebView.retry()` in the page to load the failed URL again.
- **Certificate errors:** the `ServerCertificateError` event. Invalid certificates are rejected unless the app sets `Proceed = true`.
- **Headers and POST:** `LoadUrl(url, headers)` and `PostUrlAsync(url, content, headers)`. Android posts form-urlencoded bodies only, without extra headers.

### Changed

- The web view now uses subclasses of MAUI's platform delegates: `MauiWebViewClient` and `MauiWebChromeClient` on Android, `MauiWebViewNavigationDelegate` and `MauiWebViewUIDelegate` on iOS. MAUI behaviour (navigation events, alerts, file pickers, fullscreen video) is unchanged.

### Fixed

- CI runs the test project again.

## [1.1.0] - 2026-11-04

The JavaScript bridge release: the page and the app can talk to each other, with local HTML and with the remote sites you allow.

### Added

- **Messages in both directions.** The page calls `AdvancedWebView.postMessage(data)` and the app receives `MessageReceived` (`Message`, `Json`, `GetJson<T>()`, `Origin`, `IsMainFrame`). The app calls `PostMessageAsync(...)` and the page receives it with `AdvancedWebView.addEventListener("message", ...)`.
- **C# handlers the page awaits as Promises.** `RegisterHandler(...)`, `RegisterRawHandler(...)` and `UnregisterHandler(...)` in C#; `await AdvancedWebView.invoke(name, args)` in JavaScript.
  - Throw `BridgeException(code, message)` to reject with your own `error.code`. Built-in codes: `MethodNotFound`, `InvalidArguments`, `Timeout`, `HandlerError`, `OriginNotAllowed`.
  - Calls still running when the page navigates away are cancelled through the handler's `CancellationToken`.
  - `Bridge.InvokeTimeout` (default 30 s) and `Bridge.IncludeExceptionDetails` (default off).
- **Typed calls to page functions:** `InvokeJavaScriptAsync(...)`, `InvokeJavaScriptAsync<T>(...)` and `InvokeJavaScriptRawAsync(...)`. Arguments are passed as JSON data, Promises are awaited, and JavaScript errors raise `JavaScriptException` with the JavaScript stack.
- **Injected scripts and styles:** `UserScripts` (inline or from `Resources/Raw`, at document start or end, main frame only or all frames, optionally limited to some origins) and `UserStyleSheets`.
- **Per-origin security:** `Bridge.AllowedOrigins` (`https://example.com`, `https://example.com:8443`, `https://*.example.com`, `*`) and `Bridge.AllowSubframes`.
- `AdvancedWebView.ready` (Promise) and the `advancedwebviewready` event in the page.
- Overloads that take `JsonTypeInfo<T>` for trimming and Native AOT.
- **Bridge** tab in the sample app.
- Test project `tests/AdvancedWebView.Tests`: 76 end-to-end tests that run the bridge script in Jint against the real C# core, also in CI.

### Security

- **The bridge is closed to remote sites by default.** Local content (`HtmlWebViewSource`, files packaged with the app) can always use it; remote origins must be listed in `Bridge.AllowedOrigins`. Messages from other origins are dropped with a warning in the log, and their `invoke` calls fail with `OriginNotAllowed`.
- Iframes cannot use the bridge unless `Bridge.AllowSubframes` is `true`; replies go back to the frame that made the call.

### Changed

- Android: new dependency `Xamarin.AndroidX.WebKit` 1.14.0.1, aligned with the AndroidX versions used by .NET MAUI 10. The bridge needs an Android System WebView that supports `WebMessageListener`; on older WebViews it is disabled and a warning is logged.
- CI runs the test project; super-linter removed. `global.json` opts into Microsoft.Testing.Platform for `dotnet test`.

## [1.0.0] - 2026-11-04

First release for .NET 10.

### Added

- `AdvancedWebView` control for .NET MAUI 10 on Android (API 21+) and iOS (15+), built on the MAUI `WebView` handler, so `Navigating`, `Navigated`, `Cookies`, `UserAgent` and JavaScript alerts keep working.
- Registration with `builder.UseAdvancedWebView()`.
- Properties: `JavaScriptEnabled`, `JavaScriptCanOpenWindowsAutomatically`, `ScrollBouncesEnabled`, `MediaPlaybackRequiresUserGesture`, `AllowsInlineMediaPlayback` (iOS), `AllowMixedContent` (Android), `AllowFileAccess` (Android), `CacheMode` (Android).
- `ClearCache()` on Android and iOS.
- NuGet package `Mafesoft.Maui.AdvancedWebView` with README, symbols and SourceLink.
- Sample app in `samples/AdvancedWebView.Sample`.
- CI: build and pack on macOS; publishing to NuGet when a `v*.*.*` tag is pushed.

### Security

- Mixed content and file access are off by default on Android.

[1.7.1]: https://github.com/fmazzant/AdvancedWebView/compare/v1.7.0...v1.7.1
[1.7.0]: https://github.com/fmazzant/AdvancedWebView/compare/v1.6.0...v1.7.0
[1.6.0]: https://github.com/fmazzant/AdvancedWebView/compare/v1.5.1...v1.6.0
[1.5.1]: https://github.com/fmazzant/AdvancedWebView/compare/v1.5.0...v1.5.1
[1.5.0]: https://github.com/fmazzant/AdvancedWebView/compare/v1.4.0.1...v1.5.0
[1.4.0.1]: https://github.com/fmazzant/AdvancedWebView/compare/v1.4.0...v1.4.0.1
[1.4.0]: https://github.com/fmazzant/AdvancedWebView/compare/v1.3.0...v1.4.0
[1.3.0]: https://github.com/fmazzant/AdvancedWebView/compare/v1.2.0...v1.3.0
[1.2.0]: https://github.com/fmazzant/AdvancedWebView/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/fmazzant/AdvancedWebView/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/fmazzant/AdvancedWebView/releases/tag/v1.0.0
