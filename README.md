# AdvancedWebView

[![NuGet](https://img.shields.io/nuget/v/Mafesoft.Maui.AdvancedWebView?style=flat-square&label=nuget)](https://www.nuget.org/packages/Mafesoft.Maui.AdvancedWebView)
[![Downloads](https://img.shields.io/nuget/dt/Mafesoft.Maui.AdvancedWebView?style=flat-square&label=downloads)](https://www.nuget.org/packages/Mafesoft.Maui.AdvancedWebView)
[![Build](https://img.shields.io/github/actions/workflow/status/fmazzant/AdvancedWebView/ci.yml?branch=main&style=flat-square&label=build)](https://github.com/fmazzant/AdvancedWebView/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue?style=flat-square)](https://github.com/fmazzant/AdvancedWebView/blob/main/LICENSE)
[![CodeQL](https://img.shields.io/github/actions/workflow/status/fmazzant/AdvancedWebView/codeql.yml?branch=main&style=flat-square&label=codeql)](https://github.com/fmazzant/AdvancedWebView/actions/workflows/codeql.yml)
[![.NET](https://img.shields.io/badge/.NET-10%20(MAUI)-512BD4?style=flat-square)](#)
[![Platforms](https://img.shields.io/badge/platforms-Android%20%7C%20iOS%20%7C%20Mac%20Catalyst%20%7C%20Windows-lightgrey?style=flat-square)](#)

AdvancedWebView is a lightweight `WebView` for .NET MAUI (Android, iOS, Mac Catalyst and Windows). It extends the built-in MAUI `WebView`, so navigation events, cookies and user agent keep working, and it adds platform settings that the standard control does not expose.

If AdvancedWebView is useful to you, consider [supporting the project](#support). ☕

## Why AdvancedWebView

| Feature | MAUI `WebView` | AdvancedWebView |
|---|---|---|
| Navigation, cookies, user agent, `EvaluateJavaScriptAsync` | ✔ | ✔ (inherited) |
| JS ↔ C# bridge for remote pages, with origin checks | ✘ (`HybridWebView` targets app-bundled content) | ✔ Messages both ways, C# handlers with results, script and CSS injection. See [JavaScript bridge](#javascript-bridge) |
| File upload | Android: single file only, no `capture` | ✔ `multiple`, `accept`, camera; custom picker with `FileChooserRequested`. See [File upload](#file-upload) |
| Downloads | Ignored on Android, navigation fails on iOS | ✔ `DownloadRequested`, `SaveToAsync` with the web view's cookies, `blob:` and `data:`. See [Downloads](#downloads) |
| Camera, microphone, location | Always denied on Android | ✔ `PermissionRequested` (`Grant`, `Deny`, `AskUser`). See [Permissions](#permissions) |
| Fullscreen | No events | ✔ `FullscreenChanged`, `IsFullscreen`, back button on Android. See [Fullscreen](#fullscreen) |
| `target="_blank"` and `window.open` | No control | ✔ `NewWindowRequested`: same view, browser or cancel. See [New windows](#new-windows) |
| `tel:`, `mailto:`, `intent://` links | Error page | ✔ Opened by the system; `InternalHosts` sends other sites to the browser. See [External links](#external-links) |
| Load failures | No error details | ✔ Typed errors (no internet, timeout, SSL, HTTP status) and a custom `ErrorPageHtml`. See [Load failures and error page](#load-failures-and-error-page) |
| Web process crashes | Android ends the app, iOS shows a blank page | ✔ `WebProcessTerminated`; the view recovers and reloads the page. See [Web process crashes](#web-process-crashes) |
| HTTP authentication (Basic, Digest, NTLM) | Cancelled on Android and iOS | ✔ `HttpAuthenticationRequested` with the app's credentials. See [HTTP authentication](#http-authentication) |
| Client certificates (mutual TLS) | Cancelled on Android and iOS | ✔ `ClientCertificateRequested` with the app's certificate. See [Client certificates](#client-certificates) |
| Page state | ✘ | ✔ Bindable `Progress`, `IsLoading`, `Title`, `CurrentUrl`. See [Page state](#page-state) |
| Platform settings (zoom, text zoom, transparency, mixed content, cache mode, dark mode…) | ✘ | ✔ See [Properties](#properties) |
| Remote debugging | ✘ | ✔ `IsInspectable`. See [Debugging the page](#debugging-the-page) |
| Custom headers and POST | ✘ | ✔ `LoadUrl(url, headers)`, `PostUrlAsync`. See [Headers and POST](#headers-and-post) |
| Cookies and website data | `Cookies` container only | ✔ `CookieManager`, `ClearWebsiteDataAsync`. See [Cookies and website data](#cookies-and-website-data) |
| Screenshots, PDF, printing | ✘ | ✔ `CaptureAsync`, `ExportPdfAsync`, `PrintAsync`. See [Screenshots](#screenshots) and [PDF and printing](#pdf-and-printing) |
| Find in page | ✘ | ✔ `FindAsync` with match count, `FindNext`, `FindPrevious`. See [Find in page](#find-in-page) |

### Compared with the alternatives

| | MAUI `WebView` | MAUI `HybridWebView` | Plugin.Maui.CustomWebview | AdvancedWebView |
|---|---|---|---|---|
| No extra package | ✔ Built in | ✔ Built in, .NET 9 or later | ✘ NuGet package | ✘ NuGet package |
| Platforms | Android, iOS, Mac Catalyst, Windows | Android, iOS, Mac Catalyst, Windows | Android, iOS | Android, iOS, Mac Catalyst, Windows |
| Remote web sites | ✔ | ✘ Made for content packaged with the app | ✔ | ✔ |
| JS ↔ C# bridge | ✘ `EvaluateJavaScriptAsync` only | ✔ For the content packaged with the app | ✔ | ✔ Also for remote sites, with origin checks |
| Custom HTTP headers | ✘ | — | ✔ | ✔ `LoadUrl(url, headers)`, `PostUrlAsync` |
| File upload, downloads, permissions | ⚠️ See the table above | — | ✘ Not in its features | ✔ |
| Maintained with .NET MAUI, documented on Microsoft Learn | ✔ | ✔ | ✘ | ✘ |
| Community | ✔ Part of .NET MAUI | ✔ Part of .NET MAUI | ⚠️ Small (4 GitHub stars, last release 2025-10-23) | ⚠️ Small |

✔ available, ⚠️ partial, ✘ not available, — not covered by its documentation. Checked on 14 November 2026 against
the .NET MAUI documentation and the Plugin.Maui.CustomWebview README.

### When to choose something else

- **MAUI `WebView`** for simple pages: showing a site or local HTML with the navigation events and
  `EvaluateJavaScriptAsync` needs no extra package, and the control is maintained with .NET MAUI.
- **MAUI `HybridWebView`** (.NET 9 or later) when the web content is packaged with the app (HTML, JavaScript and CSS
  in `Resources/Raw`) and has to talk to C#: the JS ↔ C# bridge is built in.
- **`BlazorWebView`** (`Microsoft.AspNetCore.Components.WebView.Maui`) to build the UI with Blazor components that run
  in .NET inside the app.

## Requirements

- .NET 10
- Android 6.0 (API 23) or later
- iOS 15 or later
- Mac Catalyst 15 (macOS 12) or later. The .NET 10 Mac Catalyst workload 27 builds apps for Mac Catalyst 17 (macOS 14) or later only: set `SupportedOSPlatformVersion` to 17.0 for `net10.0-maccatalyst` in the app project
- Windows 10 version 1809 (build 17763) or later, with the WebView2 Runtime

## Installation

```shell
dotnet add package Mafesoft.Maui.AdvancedWebView
```

Register the handler in `MauiProgram.cs`:

```csharp
using Mafesoft.Maui.Controls;

builder
    .UseMauiApp<App>()
    .UseAdvancedWebView();
```

### Mac Catalyst

Mac Catalyst uses the same `WKWebView` code as iOS: everything this page says about iOS applies to the Mac too, including the version notes (Mac Catalyst follows the iOS version numbers: Mac Catalyst 16.4 is macOS 13.3). The differences:

- **Sandbox entitlements.** Mac apps run in the App Sandbox, so each capability needs an entry in `Platforms/MacCatalyst/Entitlements.plist`: `com.apple.security.network.client` to load web pages, `com.apple.security.device.camera` and `com.apple.security.device.audio-input` for `getUserMedia`, `com.apple.security.personal-information.location` for `navigator.geolocation`, and `com.apple.security.files.user-selected.read-write` (file upload) or `com.apple.security.files.downloads.read-write` (saving downloads to the Downloads folder).
- **File upload** shows the macOS open panel. `capture` has no effect.
- **Zoom** is the trackpad pinch; `ZoomEnabled = false` turns it off.
- **Debugging:** with `IsInspectable` on, the page appears directly in the *Develop* menu of Safari on the same Mac.

The Info.plist usage descriptions listed below for iOS are needed on the Mac too.

### Windows

On Windows the control is WebView2 (Microsoft Edge, Chromium). The app needs the [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/), which Windows 11 and up-to-date Windows 10 already have. The tables on this page have no Windows column: the features work as described, with these differences.

- **Bridge, user scripts and styles** work as on the other platforms, iframes included. Local HTML (`HtmlWebViewSource`) counts as local content for `AllowedOrigins`.
- **Settings:** `JavaScriptEnabled`, `IsInspectable`, `ZoomEnabled` (Ctrl + wheel and pinch), `IsTransparent` and `PreferredColorScheme` apply at once. WebView2 has DevTools on by default; AdvancedWebView turns them off unless `IsInspectable` is on.
  - `MediaPlaybackRequiresUserGesture = false` (the default) is a browser argument, read when the first web view of the app starts.
  - `PreferredColorScheme` belongs to the WebView2 profile, so every web view of the app shares it.
  - `TextZoom` sets the CSS `zoom` of the page: it scales the whole page, as on iOS.
  - `ScrollBouncesEnabled`, `AllowsInlineMediaPlayback`, `LinkPreviewEnabled`, `AlgorithmicDarkening` and the Android-only settings have no effect.
- **Page state:** WebView2 reports no load progress, so `Progress` moves in steps: 0.1 when the load starts, 0.5 when content arrives, 0.8 when the DOM is ready, then 1.
- **New windows:** `window.open` without a user gesture is blocked while `JavaScriptCanOpenWindowsAutomatically` is `false`. `IsUserGesture` comes from WebView2. A form posted to `target="_blank"` opens as a GET.
- **External links:** schemes WebView2 hands to Windows (`mailto:`, `tel:`, `ms-settings:` and others) follow `ExternalSchemes` and `ExternalLinkOpening`, without WebView2's confirmation dialog.
- **Load failures:** the server's HTTP error page appears briefly before `ErrorPageHtml` replaces it.
- **Downloads:** `DownloadBehavior.SystemDownloadManager` lets WebView2 save the file to the Downloads folder, with its own download UI.
- **File upload** shows the Windows open dialog. `FileChooserRequested` is not raised.
- **Permissions:** `AskUser` shows WebView2's dialog for the site. Windows privacy settings (camera, microphone, location) still apply. A packaged (MSIX) app needs the `webcam`, `microphone` and `location` capabilities in `Package.appxmanifest`.
- **Fullscreen:** the app window goes fullscreen with the page. WebView2 fills only its own area, so hide the rest of the page in `FullscreenChanged`. With `FullscreenEnabled = false` the page leaves fullscreen right away.
- **Cookies and website data:** WebView2 exposes them only through a loaded web view. Before the first `AdvancedWebView` is loaded, `CookieManager` and `ClearWebsiteDataAsync` wait for it. `WebsiteDataTypes.SessionStorage` is not stored, so there is nothing to clear.

## Usage

```xml
<ContentPage xmlns:awv="clr-namespace:Mafesoft.Maui.Controls;assembly=Mafesoft.Maui.AdvancedWebView">
    <awv:AdvancedWebView
        x:Name="WebView"
        Source="https://dotnet.microsoft.com"
        JavaScriptEnabled="True"
        ScrollBouncesEnabled="False"
        Navigating="OnNavigating" />
</ContentPage>
```

```csharp
// Block a URL
void OnNavigating(object sender, WebNavigatingEventArgs e)
{
    if (e.Url.StartsWith("https://ads.")) e.Cancel = true;
}

// Clear the HTTP cache
WebView.ClearCache();
```

## Properties

| Property | Default | Android | iOS | Notes |
|---|---|:-:|:-:|---|
| `JavaScriptEnabled` | `true` | ✔ | ✔ | iOS: read when the view is created |
| `JavaScriptCanOpenWindowsAutomatically` | `false` | ✔ | ✔ | iOS: read when the view is created |
| `ScrollBouncesEnabled` | `false` | ✔ | ✔ | Android: overscroll glow |
| `MediaPlaybackRequiresUserGesture` | `false` | ✔ | ✔ | iOS: read when the view is created |
| `AllowsInlineMediaPlayback` | `true` | | ✔ | Read when the view is created |
| `AllowMixedContent` | `false` | ✔ | | HTTP resources in HTTPS pages |
| `AllowFileAccess` | `false` | ✔ | | `file://` and `content://` URLs |
| `CacheMode` | `Default` | ✔ | | `Default`, `NoCache`, `CacheOnly`, `CacheElseNetwork` |
| `NewWindowBehavior` | `OpenInSameView` | ✔ | ✔ | `target="_blank"` and `window.open`: `OpenInSameView`, `OpenInBrowser`, `Cancel` |
| `IsInspectable` | `false` | ✔ | ✔ | Debug with Chrome DevTools / Safari Web Inspector; iOS 16.4 or later. See [Debugging the page](#debugging-the-page) |
| `FullscreenEnabled` | `true` | ✔ | ✔ | Fullscreen video and `element.requestFullscreen`. See [Fullscreen](#fullscreen) |
| `PermissionRequestBehavior` | `AskUser` | ✔ | ✔ | Camera, microphone and location asked by the page: `AskUser`, `Grant`, `Deny`. See [Permissions](#permissions) |
| `DownloadBehavior` | `Event` | ✔ | ✔ | `Event`, `SystemDownloadManager` (Android), `Ignore`. See [Downloads](#downloads) |
| `ZoomEnabled` | `true` | ✔ | ✔ | Pinch zoom. Android: built-in zoom without the +/- buttons. iOS: `user-scalable=no` when off |
| `TextZoom` | `100` | ✔ | ✔ | Text size in percent (10–500). iOS scales the whole page (`pageZoom`, iOS 14 or later) |
| `IsTransparent` | `false` | ✔ | ✔ | The app shows through where the page has no background |
| `TextSelectionEnabled` | `true` | ✔ | ✔ | Off: no text selection (form fields stay editable); iOS also loses the long-press menu |
| `LinkPreviewEnabled` | `true` | | ✔ | Link preview on long press |
| `ContextMenuEnabled` | `true` | ✔ | ✔ | Long-press / right-click menu. See [Context menu](#context-menu) |
| `PreferredColorScheme` | `Auto` | | ✔ | `prefers-color-scheme`: `Auto`, `Light`, `Dark`. Android follows the app's theme |
| `AlgorithmicDarkening` | `false` | ✔ | | Darkens pages without a dark theme while the app's theme is dark |

### Pull to refresh

Wrap the web view in a MAUI `RefreshView`. MAUI starts the refresh only when the page is scrolled to the top:

```xml
<RefreshView x:Name="Refresh" Refreshing="OnRefreshing">
    <awv:AdvancedWebView x:Name="WebView" Navigated="OnNavigated" />
</RefreshView>
```

```csharp
void OnRefreshing(object sender, EventArgs e) => WebView.Reload();
void OnNavigated(object sender, WebNavigatedEventArgs e) => Refresh.IsRefreshing = false;
```

### File upload

`<input type="file">` works on both platforms, with `accept`, `multiple` and `capture`:

- **Android:** MAUI's picker handles a single file. For `multiple` and `capture`, AdvancedWebView uses MAUI `FilePicker` and `MediaPicker` instead. MAUI's own picker returns only one file and ignores `capture`. Handle `FileChooserRequested` to show your own picker:

  ```csharp
  webView.FileChooserRequested += async (s, e) =>
  {
      // e.AcceptTypes, e.AllowsMultiple, e.IsCaptureEnabled
      e.Handled = true; // before the first await
      var photo = await MediaPicker.Default.CapturePhotoAsync();
      e.SetResult(photo is null ? null : [photo.FullPath]); // always call it, null when cancelled
  };
  ```

- **iOS:** WKWebView shows the system picker (photo library, camera, files), which already supports `accept`, `multiple` and `capture`. `FileChooserRequested` is not raised.

Manifest and Info.plist entries for the camera and the photo library:

| Platform | Entries |
|---|---|
| Android | `<uses-permission android:name="android.permission.CAMERA" />`, and `<queries>` with the `android.media.action.IMAGE_CAPTURE` and `VIDEO_CAPTURE` intents (needed by `MediaPicker` on Android 11 or later) |
| iOS | `NSCameraUsageDescription`, `NSPhotoLibraryUsageDescription`, `NSMicrophoneUsageDescription` (for videos) |
| Mac Catalyst | As iOS, plus the `com.apple.security.files.user-selected.read-write` entitlement |

### Downloads

A download starts in several ways:

- a link to a file the web view cannot show, for example a ZIP;
- an answer with `Content-Disposition: attachment`;
- a link with the `download` attribute, also to `blob:` and `data:` URLs.

```csharp
webView.DownloadBehavior = DownloadBehavior.Event; // default; SystemDownloadManager (Android), Ignore

webView.DownloadRequested += async (s, e) =>
{
    // e.Url, e.SuggestedFileName, e.MimeType, e.ContentLength
    var path = Path.Combine(FileSystem.CacheDirectory, e.SuggestedFileName);
    await e.SaveToAsync(path, new Progress<double>(p => DownloadProgress = p));
};
```

- `SaveToAsync` downloads with the web view's cookies (HttpOnly ones too) and user agent, so files behind a login work.
  - For `blob:` URLs it reads the blob from the page through the bridge, so the page must not revoke the blob URL right after the click.
  - For `data:` URLs it decodes the data.
  - If the download fails or is cancelled, the partial file is deleted.
- `SystemDownloadManager` (Android): when the handler does not call `SaveToAsync` (or set `e.Cancel`), Android's download manager saves the file to the public Downloads folder and shows a notification. It handles http and https only. Android 9 and earlier need `WRITE_EXTERNAL_STORAGE`. On iOS it behaves like `Event`.
- Before, Android ignored downloads, and on iOS a file WebKit could not show made the navigation fail. A PDF without `Content-Disposition: attachment` is still shown in the page on iOS, as in Safari.

### Permissions

Pages ask for the camera and the microphone with `getUserMedia`, and for the location with `navigator.geolocation`:

```csharp
webView.PermissionRequestBehavior = PermissionDecision.AskUser; // default; Grant, Deny

webView.PermissionRequested += async (s, e) =>
{
    // e.Origin, e.Permissions (Camera | Microphone | Geolocation), e.Decision
    using var deferral = e.GetDeferral(); // before the first await: the page waits for the answer
    e.Decision = await page.DisplayAlertAsync("Camera", $"{e.Origin?.Host} wants to use the camera", "Allow", "Deny")
        ? PermissionDecision.Grant
        : PermissionDecision.Deny;
};
```

| Decision | Android | iOS |
|---|---|---|
| `AskUser` | Like `Grant`: Android has no per-site dialog. Handle `PermissionRequested` to show your own | WebKit asks the user for the site |
| `Grant` | The page gets what the app has. The OS permission dialog appears the first time | The page gets it without WebKit's dialog. The OS dialog appears the first time |
| `Deny` | The page's request fails | The page's request fails |

- Before, on Android, these requests were always refused.
- iOS has no hook for the location: WebKit asks the user for each site, and `PermissionRequested` is raised only for the camera and the microphone.
- `getUserMedia` needs a secure context (`https://`).

Manifest and Info.plist entries:

| Platform | Entries |
|---|---|
| Android | `CAMERA`, `RECORD_AUDIO`, `MODIFY_AUDIO_SETTINGS`, `ACCESS_COARSE_LOCATION`, `ACCESS_FINE_LOCATION` |
| iOS | `NSCameraUsageDescription`, `NSMicrophoneUsageDescription`, `NSLocationWhenInUseUsageDescription` |
| Mac Catalyst | As iOS, plus the `com.apple.security.device.camera`, `com.apple.security.device.audio-input` and `com.apple.security.personal-information.location` entitlements |

### Fullscreen

```csharp
webView.FullscreenChanged += (s, e) =>
{
    Shell.SetNavBarIsVisible(this, !e.IsFullscreen);
    Shell.SetTabBarIsVisible(this, !e.IsFullscreen);
};
```

- `IsFullscreen` (read-only, bindable) and `FullscreenChanged` report fullscreen of the page.
- **Android:** a video player's fullscreen button and `element.requestFullscreen()` show the content over the whole app and hide the system bars (MAUI does this). AdvancedWebView adds the back button, which leaves fullscreen, and leaves fullscreen when the view goes away. With `FullscreenEnabled = false` the request is refused.
- **iOS:** `FullscreenEnabled` turns on the HTML fullscreen API (`element.requestFullscreen()`, iOS 16.4 or later). It is read when the view is created. Videos also have the native player's fullscreen. WebKit does not report it, so `FullscreenChanged` is raised only for element fullscreen (iOS 16 or later).

Inherited from the MAUI `WebView`: `Source`, `UserAgent`, `Cookies`, `Navigating`, `Navigated`, `EvaluateJavaScriptAsync`, `GoBack`, `GoForward`, `Reload`.

### Page state

Read-only bindable properties, updated by the web view on Android and iOS:

| Property | Type | Description |
|---|---|---|
| `Progress` | `double` | Load progress of the current page, from 0 to 1 |
| `IsLoading` | `bool` | Whether a page is loading |
| `Title` | `string?` | `document.title`; `null` when the page has none |
| `CurrentUrl` | `string?` | URL of the current page; also follows `history.pushState`, which does not raise `Navigated` |

```xml
<ProgressBar Progress="{Binding Progress, Source={x:Reference WebView}}"
             IsVisible="{Binding IsLoading, Source={x:Reference WebView}}" />
<Label Text="{Binding Title, Source={x:Reference WebView}}" />
<Label Text="{Binding CurrentUrl, Source={x:Reference WebView}}" />
```

### New windows

Links with `target="_blank"` and calls to `window.open(url)` follow `NewWindowBehavior`. Handle `NewWindowRequested` to decide per URL:

```csharp
webView.NewWindowBehavior = NewWindowAction.OpenInSameView; // default

webView.NewWindowRequested += (s, e) =>
{
    // e.Url, e.IsUserGesture
    if (!e.Url.StartsWith("https://shop.example.com"))
        e.Action = NewWindowAction.OpenInBrowser; // OpenInSameView, OpenInBrowser, Cancel
};
```

- `OpenInSameView` raises `Navigating` as a normal navigation, so URLs you block there stay blocked.
- `window.open` without a user gesture is blocked by the web view while `JavaScriptCanOpenWindowsAutomatically` is `false` (the default). `window.open()` without a URL is ignored.
- iOS does not report the user gesture of `window.open`. `IsUserGesture` is `true` for links, and for `window.open` while `JavaScriptCanOpenWindowsAutomatically` is `false`; otherwise `window.open` is reported as `false`.
- Android: a form with `target="_blank"` and `method="post"` opened in the same view is loaded as a GET, without its body. iOS keeps the POST.

### External links

The web view cannot load `tel:`, `mailto:` and other app links, and shows an error page for them. AdvancedWebView hands them to the system instead. It can also send web sites you do not own to the system browser:

```csharp
webView.ExternalSchemes = ["tel", "mailto", "sms", "geo", "maps", "whatsapp", "intent", "market", "itms-apps"]; // default
webView.InternalHosts = ["example.com", "*.example.com"]; // default: empty, every site stays inside

webView.ExternalLinkOpening += (s, e) =>
{
    // e.Url, e.Reason (Scheme or Host)
    e.Cancel = true; // the system does not open it, and the web view does not load it: handle it yourself
};
```

- `Navigating` is raised first. A URL cancelled there is not opened outside either.
- `InternalHosts`: `"example.com"` matches that host only, `"*.example.com"` its subdomains only. Only the top-level page is checked, so iframes from other hosts still load. Links opened as new windows in the same view follow the same rules.
- Android `intent://` URLs open the app they name, limited to activities that accept browser links (as Chrome does). When no app handles them, the web view loads their `S.browser_fallback_url`.
- Links leave the app through MAUI `Launcher.OpenAsync`. On iOS a scheme like `whatsapp:` opens only if the app is installed. You do not need `LSApplicationQueriesSchemes` or Android `<queries>` entries for this.

### Load failures and error page

```csharp
webView.NavigationFailed += (s, e) =>
{
    // e.Url, e.Error, e.HttpStatusCode, e.Description
    if (e.Error == WebNavigationError.HttpError && e.HttpStatusCode == 404)
        e.ShowErrorPage = false; // keep the server's own 404 page
};

webView.ErrorPageHtml = """
    <h1>Page not available</h1>
    <p>{{description}}</p>
    <button onclick="AdvancedWebView.retry()">Retry</button>
    """;

webView.ServerCertificateError += (s, e) => e.Proceed = false; // default: reject
```

| `WebNavigationError` | Android | iOS (`NSURLErrorDomain`) |
|---|---|---|
| `NoInternet` | `net::ERR_INTERNET_DISCONNECTED` | `-1009`, `-1020`, `-1005` |
| `Timeout` | `ERROR_TIMEOUT` | `-1001` |
| `HostNotFound` | `ERROR_HOST_LOOKUP`, `ERROR_CONNECT` | `-1003`, `-1004`, `-1006` |
| `SslError` | `ERROR_FAILED_SSL_HANDSHAKE`, rejected certificate | `-1200` … `-1206` |
| `HttpError` | HTTP status ≥ 400 | HTTP status ≥ 400 |
| `Cancelled` | `net::ERR_ABORTED` | `-999`, WebKit `102` |
| `Unknown` | anything else | anything else |

- Only the top-level page is reported. Failures of iframes and of resources such as images are not.
- `ErrorPageHtml` placeholders: `{{url}}`, `{{description}}`, `{{error}}`, `{{statusCode}}`. They are HTML-encoded. The page is shown for every error except `Cancelled`. Set `e.ShowErrorPage = false` to keep the current page.
- `AdvancedWebView.retry()` loads the failed URL again as a normal navigation, so it raises `Navigating`. It needs JavaScript and the bridge. The error page is local content, so it can use the bridge whatever `Bridge.AllowedOrigins` says.
- Invalid certificates are rejected unless a `ServerCertificateError` handler sets `e.Proceed = true`. Do this only during development, for example for a local server with a self-signed certificate. Accepting every certificate exposes the connection to interception, and Google Play rejects apps that do it.

### Web process crashes

The page is rendered by a separate process, which can crash or be ended by the system (for example for low memory). Without handling, Android ends the whole app and iOS leaves a blank page. AdvancedWebView recovers on every platform and loads the page again:

```csharp
webView.WebProcessTerminated += (s, e) =>
{
    // e.Reason: Crashed, KilledByOs or Unknown; e.Url: the page that was shown
    e.Reload = false; // to stay on an empty page instead, for example to show your own message
};
```

| Platform | What happens |
|---|---|
| Android 8.0+ | The `WebView` cannot be used any more: the control replaces it with a new one, in the same place of the layout. History and page state are lost. Android 6 and 7 do not report the crash, and the app is ended. |
| iOS, Mac Catalyst | The `WKWebView` is kept and loads the page again. WebKit does not say why the process ended (`Unknown`). |
| Windows | Renderer process: the page is loaded again in the same `WebView2`. Browser process: the control replaces the `WebView2` with a new one, as on Android. |

- The event is raised after the control has recovered, on the main thread. JavaScript state is lost on every platform; with `Reload`, `Navigated` follows.
- MAUI's own `ProcessTerminated` is still raised where MAUI raises it (Android, Windows).
- To try it, the sample app has a **Crash** button: on Android it loads `chrome://crash`, on Windows it ends the renderer processes. iOS has no public way to end the process.

### HTTP authentication

Pages protected by HTTP authentication (Basic, Digest, NTLM, Negotiate) raise `HttpAuthenticationRequested`. Answer with the credentials, or cancel:

```csharp
webView.HttpAuthenticationRequested += async (s, e) =>
{
    // e.Host, e.Realm, e.Scheme, e.IsProxy, e.PreviousFailureCount
    if (e.PreviousFailureCount >= 3)
    {
        e.Cancel(); // stop after three wrong attempts
        return;
    }

    using var deferral = e.GetDeferral(); // before the first await
    var login = await ShowLoginAsync(e.Host, e.Realm); // your own dialog
    if (login is null)
        e.Cancel();
    else
        e.Proceed(login.User, login.Password);
};
```

- Without a handler, the platform's default applies: Android and iOS send no credentials, WebView2 on Windows shows its own login dialog.
- `Cancel()` sends no credentials: the page shows the server's answer, usually a 401 page.
- The platform keeps accepted credentials for the session, so the event is usually raised once per site.
- What each platform reports: `Scheme` is `Unknown` on Android, which reports host and realm only. `IsProxy` is reported on iOS and Mac Catalyst only. `PreviousFailureCount` comes from iOS; on Android and Windows the control counts the attempts for the host and realm until a page loads.
- Basic sends the password base64-encoded, not encrypted: use it only over https.

### Client certificates

Servers that require a client certificate (mutual TLS, common in enterprise and banking apps) raise `ClientCertificateRequested`. Answer with an `X509Certificate2` that has its private key, or leave `Certificate` null to continue without one:

```csharp
webView.ClientCertificateRequested += async (s, e) =>
{
    // e.Host, e.Port, e.AcceptableIssuers (the CAs the server accepts)
    using var deferral = e.GetDeferral(); // before the first await
    var pfx = await LoadPfxBytesAsync(); // for example from SecureStorage
    e.Certificate = X509CertificateLoader.LoadPkcs12(pfx, password, X509KeyStorageFlags.Exportable);
};
```

- Without a handler, the platform's default applies: Android and iOS continue without a certificate, WebView2 on Windows lets the user pick one from the Windows certificate store.
- On Android, iOS and Mac Catalyst the private key is handed to the platform: load the certificate with `X509KeyStorageFlags.Exportable`. Add intermediate certificates to `e.IntermediateCertificates` when the server does not know the issuer of the client certificate.
- WebView2 on Windows can only send a certificate of the Windows certificate store that the server accepts. `e.AvailableCertificates` lists them (without private keys): pick one of them, for example by subject. Any other certificate is ignored with a warning in the log.
- The platforms remember the answer for the host and port while the app runs, so the event is usually raised once per server.
- To try it, open `https://client.badssl.com/` and answer with the [badssl.com client certificate](https://badssl.com/download/) (password `badssl.com`).

### Web requests and custom schemes

The app can answer the page's requests itself: serve its own files from a custom scheme such as `app://`, block requests, or replace them.

```csharp
webView.CustomSchemes.Add("app"); // before the control is shown
webView.Source = "app://localhost/index.html";

webView.WebResourceRequested += async (s, e) =>
{
    // e.Url, e.Method, e.Headers, e.ResourceType, e.IsCustomScheme
    if (e.Url.Contains("/ads/"))
    {
        e.Response = new WebResourceResponse(403); // block it
        return;
    }

    if (!e.IsCustomScheme)
        return; // the web view loads it

    using var deferral = e.GetDeferral(); // before the first await
    var path = "app/" + new Uri(e.Url).AbsolutePath.TrimStart('/'); // Resources/Raw/app/...
    e.Response = new WebResourceResponse(
        await FileSystem.OpenAppPackageFileAsync(path), WebResourceResponse.GetContentType(path));
};
```

- Leave `e.Response` null to let the web view load the request. A custom-scheme request without a response fails with 404.
- `new WebResourceResponse(stream, contentType, statusCode)` serves content; `new WebResourceResponse(404)` answers without content; `Headers` adds response headers. `WebResourceResponse.GetContentType(path)` gives the MIME type of common file extensions.
- Use a host in custom-scheme URLs (`app://localhost/index.html`): relative links then work, and the page's origin is `app://localhost`.
- Pages of a custom scheme are app content: they can use the [JavaScript bridge](#javascript-bridge) without `Bridge.AllowedOrigins`, like local HTML, and `MessageReceived` reports `app://localhost` as their origin. Rules such as `app://localhost` are accepted in `AllowedOrigins` too.
- The page waits for the answer: keep the handler fast, and take a deferral for asynchronous work.

| | Android | iOS, Mac Catalyst | Windows |
|---|---|---|---|
| Custom schemes | ✔ | ✔ | ✔ |
| http and https requests | ✔ | ✘ (WebKit does not allow it) | ✔ |
| Thread of the event | **Background thread**: do not touch the UI | Main thread | Main thread |
| `ResourceType` | `Document` for the top-level page, `Unknown` otherwise | `Unknown` | Every type |
| `SetRequestHeader` (add headers to a request the web view sends) | ✘ | ✘ | ✔ |
| When `CustomSchemes` is read | Any time | When the native view is created | When the native view is created |

- **Android:** custom-scheme pages have an opaque origin in Chromium: `fetch()` and `XMLHttpRequest` to the custom scheme are blocked, while `<script>`, `<link>`, `<img>`, iframes and links work. For `fetch()` to app content, intercept an https URL instead (for example `https://appassets.androidplatform.net/`).
- **Windows:** the schemes are registered in the WebView2 environment, and every WebView2 of the app shares one browser process with the same environment options: give **every** `AdvancedWebView` of the app the same `CustomSchemes`, otherwise the later views fail to start (a warning is logged). While a `WebResourceRequested` handler is attached, WebView2 reports every request to the app, which slows down loading a little: attach it only when needed.

### JavaScript dialogs

`alert()`, `confirm()`, `prompt()` and the "leave this page?" dialog of `beforeunload` can be shown with the app's own UI, or suppressed:

```csharp
webView.JavaScriptDialogRequested += async (s, e) =>
{
    // e.Kind: Alert, Confirm, Prompt, BeforeUnload; e.Message, e.DefaultText, e.Url, e.Origin
    using var deferral = e.GetDeferral(); // before the first await: the page waits
    switch (e.Kind)
    {
        case JavaScriptDialogKind.Alert:
            await DisplayAlertAsync("Page", e.Message, "OK");
            break;
        case JavaScriptDialogKind.Prompt:
            e.Text = await DisplayPromptAsync("Page", e.Message, initialValue: e.DefaultText ?? "");
            e.Result = e.Text is not null;
            break;
        default: // Confirm, BeforeUnload
            e.Result = await DisplayAlertAsync("Page", e.Message, "OK", "Cancel");
            break;
    }
};
```

- Without a handler, the platform dialogs stay. With a handler, they are not shown: a handler that does nothing dismisses every dialog (alert closed, `confirm` returns `false`, `prompt` returns `null`, the page is not left).
- `e.Result = true` is OK: `confirm` returns `true`, `prompt` returns `e.Text` (which starts as `e.DefaultText`), `beforeunload` leaves the page. An alert ignores it.
- The event is raised on the main thread. A handler that throws cancels the dialog.

| | Android | iOS, Mac Catalyst | Windows |
|---|---|---|---|
| `alert`, `confirm`, `prompt` | ✔ | ✔ | ✔ |
| `beforeunload` | ✔ | ✘ (WebKit does not let apps show it) | ✔ |

- **Windows:** WebView2's own dialogs are turned off while a handler is attached (`AreDefaultScriptDialogsEnabled`); WebView2 may apply the change from the next page load.

### Context menu

Turn the long-press / right-click menu off, or replace it with the app's own actions:

```csharp
webView.ContextMenuEnabled = false; // no menu at all

webView.ContextMenuRequested += (s, e) =>
{
    // e.Kind: Page, Link, Image, Text, Media; e.LinkUrl, e.ImageUrl, e.SelectedText, e.Position, e.IsEditable
    if (e.Kind == ContextMenuKind.Link)
    {
        e.Handled = true; // no platform menu
        _ = ShowMyLinkMenuAsync(e.LinkUrl!);
    }
};
```

- `ContextMenuEnabled = false` removes the menu on every platform, and `ContextMenuRequested` is not raised. Text fields keep their own menu (paste) where the platform has one.
- The event is raised on the main thread, before the platform menu. `Handled = true` stops the platform menu.
- `Kind` is `Text` for selected text or a text field, then `Link` (also for an image inside a link), `Image`, `Media` and `Page`.

| | Android | iOS, Mac Catalyst | Windows |
|---|---|---|---|
| What the menu is | The long press: text selection and its action mode (a WebView has no link or image menu) | The long-press menu (and right-click on Mac) of links and images, and the text callout | WebView2's right-click / long-touch menu |
| Raised for | Every long press | Links and images | Every menu |
| `LinkUrl` | ✔ (also `tel:`, `mailto:`, `geo:` for detected numbers, addresses and places) | ✔ | ✔ |
| `ImageUrl` | ✔ (for an image inside a link, the link is not reported) | ✘ | ✔ |
| `SelectedText`, `Position` | ✘ | ✘ | ✔ |

- With the menu off, Android consumes the long press outside text fields: no text selection starts there. To keep selection and only drop the link menus, leave `ContextMenuEnabled` on and set `Handled`.
- iOS, Mac Catalyst: with the menu off the page also gets `-webkit-touch-callout: none` and its `contextmenu` event is stopped (right click on Mac Catalyst). `TextSelectionEnabled = false` and `LinkPreviewEnabled` still work on their own.

### Platform delegates

On Android, AdvancedWebView sets subclasses of MAUI's `MauiWebViewClient` and `MauiWebChromeClient`; on iOS, subclasses of `MauiWebViewNavigationDelegate` and `MauiWebViewUIDelegate`. If your app replaces them, page state, new windows, external links and error handling stop working.

## Methods

| Method | Description |
|---|---|
| `ClearCache()` | Clears the HTTP cache (memory and disk). Cookies and local storage are kept. |
| `LoadUrl(url, headers)` | Loads a page with extra HTTP headers. |
| `PostUrlAsync(url, content, headers)` | Loads a page with a POST request. |
| `ClearWebsiteDataAsync(types)` | Deletes cookies, web storage, IndexedDB, cache or service workers of every site. |
| `CaptureAsync(area)` | Screenshot of the part on screen or of the whole page. See [Screenshots](#screenshots). |
| `ExportPdfAsync(options)` | The page as a PDF, split into pages. See [PDF and printing](#pdf-and-printing). |
| `PrintAsync(jobName)` | Opens the system print dialog. |
| `FindAsync(text, caseSensitive)` | Searches the page and highlights the matches; `FindNext`, `FindPrevious`, `ClearFind`. See [Find in page](#find-in-page). |

`CookieManager` (property) reads and changes the web view's cookies. See [Cookies and website data](#cookies-and-website-data).

### Find in page

Search text in the page, highlight the matches and move between them:

```csharp
int matches = await webView.FindAsync("invoice", caseSensitive: false); // scrolls to the first match
webView.FindNext();     // wraps around to the first match
webView.FindPrevious(); // wraps around to the last match
webView.ClearFind();    // removes the highlights

webView.FindResultsUpdated += (s, e) => Status = e.Count == 0 ? "0/0" : $"{e.ActiveIndex + 1}/{e.Count}";
```

- `ActiveIndex` starts at 0 and is -1 when there is no match. `FindResultsUpdated` is raised on the main thread after each call.
- Android uses the WebView's own find (`FindAllAsync`), which is always case-insensitive: `caseSensitive` is ignored.
- iOS and Mac Catalyst: WKWebView's find reports no count, so the search runs in the page. It covers the main frame, not iframes, and a match cannot span two elements (for example half in bold). Every match is highlighted from iOS 17.2 (CSS Custom Highlight API); earlier, the active match is shown as the selection.
- Windows uses the WebView2 Find API, without its find bar. It needs a recent WebView2 Runtime: with an older one `FindAsync` returns 0 and logs a warning.
- The sample app has a find bar under the address bar.

### Screenshots

`CaptureAsync` returns MAUI's `IScreenshotResult`: save it as PNG or JPEG, or show it in an `Image`.

```csharp
var screenshot = await webView.CaptureAsync(WebCaptureArea.FullPage); // or CaptureAsync() for the part on screen
await using var file = File.Create(Path.Combine(FileSystem.CacheDirectory, "page.png"));
await screenshot.CopyToAsync(file); // ScreenshotFormat.Jpeg with a quality also works
// screenshot.Width, screenshot.Height: pixels
```

- `CaptureAsync()` captures the part of the page on screen. For an `AdvancedWebView` it takes the place of MAUI's `CaptureAsync()` view extension, with a compatible result. It reads the web view's own rendering, so the page is never blank.
- `WebCaptureArea.FullPage` captures the whole page from the top, including the parts scrolled out of view. A very long page makes a very large image.
- Call it after the page is shown. Before the view is laid out it throws `InvalidOperationException`.

| Platform | Viewport | Full page |
|---|---|---|
| Android | The WebView drawn into a bitmap | Needs `AdvancedWebView.EnableFullPageCapture()` in `MauiProgram`, before the first web view is created. It turns on `WebView.enableSlowWholeDocumentDraw` for the app, which makes drawing slower and uses more memory. Without it, `FullPage` throws `NotSupportedException` |
| iOS, Mac Catalyst | `takeSnapshot` | `createPDF` drawn into an image, iOS 14 or later |
| Windows | `CapturePreviewAsync` | DevTools protocol (`Page.captureScreenshot`), also with `IsInspectable` off |

### PDF and printing

```csharp
// The page split into pages, as when printing it: print CSS applies and the text stays selectable.
await using var pdf = await webView.ExportPdfAsync(new WebPdfOptions
{
    PaperSize = WebPaperSize.A4,            // A4, A3, A5, Letter, Legal
    Orientation = WebPageOrientation.Portrait,
    MarginMillimeters = 10,
});
await using var file = File.Create(Path.Combine(FileSystem.CacheDirectory, "page.pdf"));
await pdf.CopyToAsync(file);

await webView.PrintAsync("Invoice 42"); // the system print dialog; null names the job after the page title
```

- `ExportPdfAsync` returns the PDF as a stream positioned at the start, without showing any UI. The page's `@media print` and `@page` CSS apply, so `@page` can change the margins.
- `PrintAsync` opens the system print dialog. On iOS and Mac Catalyst the task completes when the print sheet closes. On Android and Windows it completes once the dialog is shown.

| Platform | PDF | Print |
|---|---|---|
| Android | The WebView's print document, written without the print UI | `PrintManager` (the print service UI, including *Save as PDF*) |
| iOS, Mac Catalyst | The web view's print formatter, drawn page by page | `UIPrintInteractionController` |
| Windows | `PrintToPdfStreamAsync`, without header and footer | The system print dialog (`ShowPrintUI`) |

### Cookies and website data

MAUI's `Cookies` container is copied into the web view when a page loads. `CookieManager` also lets you read the cookies back, for example to reuse the web login in `HttpClient`, and delete them:

```csharp
IReadOnlyList<Cookie> cookies = await webView.CookieManager.GetCookiesAsync(new Uri("https://example.com"));
await webView.CookieManager.SetCookieAsync(new Cookie("session", token, "/", "example.com"));
await webView.CookieManager.DeleteCookiesAsync(new Uri("https://example.com"));
await webView.CookieManager.ClearAllAsync();

// Share the web session with HttpClient
var container = new CookieContainer();
await webView.CookieManager.CopyToAsync(container, new Uri("https://example.com"));
using var client = new HttpClient(new HttpClientHandler { CookieContainer = container });

await webView.ClearWebsiteDataAsync(WebsiteDataTypes.LocalStorage | WebsiteDataTypes.IndexedDb | WebsiteDataTypes.Cache);
```

- The cookies and the website data are shared by every `AdvancedWebView` of the app (Android's `CookieManager`, iOS's default `WKWebsiteDataStore`). `CookieManager` works before the control is loaded.
- **Android returns only names and values.** The cookies it returns have the URL's host as domain and `/` as path, and no expiry, `Secure` or `HttpOnly`. `DeleteCookiesAsync` expires each name for the host and its parent domains with path `/`, so cookies set with another path may remain. Use `ClearAllAsync` to be sure. iOS returns every attribute, `HttpOnly` cookies included.
- **Android cannot clear the storage types separately.** `LocalStorage`, `SessionStorage`, `IndexedDb` and `ServiceWorkers` all clear the whole web storage.
- If you also set MAUI's `Cookies` container, its cookies are copied into the web view on navigation and can replace the ones set with `CookieManager`.

### Headers and POST

```csharp
webView.LoadUrl("https://example.com/account", new Dictionary<string, string>
{
    ["Authorization"] = $"Bearer {token}",
});

await webView.PostUrlAsync("https://example.com/login", new FormUrlEncodedContent(new Dictionary<string, string>
{
    ["user"] = "mario",
}));
```

- `Navigating` and `Navigated` are raised as for a link, and the external-link rules apply.
- The headers are never sent with the page's resources (images, scripts, API calls) or with links the user taps. For an authenticated session, prefer a cookie (`Cookies`).
- **The headers go only to the site of the URL** (same scheme, host and port), on every platform:

  | Case | Headers sent? |
  |---|---|
  | Redirect (301, 302, 303, 307, 308) to the same site | Yes |
  | Redirect to **another site**, or from https to http | **No** |
  | `Reload()` of the page loaded with the headers, while it is on the site of the URL | Yes: the request is sent again, the history does not change |
  | `Reload()` of a page reached later by a link, even on the same site | No |
  | The page's resources, links, other pages of the site | No |
  | `GoBack()` / `GoForward()` to the page | Up to the engine: Android sends them again (same site only), Windows does not, iOS usually shows the page from memory without a request |

  How the redirect to another site is handled: on Windows the library adds the headers only to the requests for the site of the URL. On Android the redirect is cancelled and its target loaded without the headers: `Navigated` is also raised for the URL that redirected, and Android 6 (API 23) cannot tell a redirect from a link, so there the headers still follow it. On iOS the request is loaded again without the headers (WebKit only removes `Authorization`): `Navigated` is raised with `Failure` for the cancelled request, then `Navigating` again for the new one.
- **The headers belong to the navigation that carries them.** If that navigation is cancelled in `Navigating`, opened as an external link, fails or is replaced by another navigation, its headers are dropped: they are never given to the next navigation to the same site. On Windows, an iframe that requests exactly the URL of the navigation in progress, before the navigation's own request, can still get them (WebView2 does not tell the frames apart).
- `Reload()` after `PostUrlAsync` is the engine's own reload.
- Android only posts `application/x-www-form-urlencoded` bodies, and cannot add headers to a POST. `PostUrlAsync` throws `NotSupportedException` otherwise. iOS supports any content type and headers.
- Call these methods after the control is loaded (for example in its `Loaded` event). Before that, they throw `InvalidOperationException`.

## JavaScript bridge

The page and the app can exchange messages and call each other, with local HTML and with the remote sites you allow. The bridge object `window.AdvancedWebView` is injected into every page before the page's own scripts run.

### Allowed origins (read this first)

Local content (an `HtmlWebViewSource`, files packaged with the app, or pages of a [custom scheme](#web-requests-and-custom-schemes)) can always use the bridge. **Remote sites cannot, until you list them:**

```csharp
webView.Bridge.AllowedOrigins = ["https://shop.example.com", "https://*.example.com"];
webView.Bridge.AllowSubframes = false; // default: iframes cannot use the bridge
```

Rules are `https://example.com`, `https://example.com:8443`, `https://*.example.com` (subdomains only, not `example.com`) or `*` (any site, not recommended). Messages from other origins are dropped, with a warning in the log, and their `invoke` calls fail with `OriginNotAllowed`.

### Messages

```csharp
// Page -> app
webView.MessageReceived += (s, e) =>
{
    string text = e.Message;              // a posted string, or the JSON of a posted object
    var order = e.GetJson<Order>();       // System.Text.Json, camelCase
    Uri? origin = e.Origin;               // e.g. https://shop.example.com
};

// App -> page
await webView.PostMessageAsync("plain text");
await webView.PostMessageAsync(new { type = "cart-updated", count = 3 });
```

```js
AdvancedWebView.postMessage({ type: "checkout", total: 42.5 });
AdvancedWebView.addEventListener("message", e => console.log(e.data));
```

### Calling C# from the page

```csharp
webView.RegisterHandler<UserRequest, User>("getUser", async (req, ct) =>
    await api.GetUserAsync(req!.Id, ct) ?? throw new BridgeException("NotFound", $"User {req.Id} does not exist."));

webView.RegisterHandler("logout", async ct => await auth.LogoutAsync());
```

```js
try {
  const user = await AdvancedWebView.invoke("getUser", { id: 1 });
} catch (err) {
  console.error(err.code, err.message); // "NotFound", "User 1 does not exist."
}
```

| `err.code` | When |
|---|---|
| `MethodNotFound` | No handler with that name |
| `InvalidArguments` | The arguments do not match the handler's request type |
| `Timeout` | The handler ran longer than `webView.Bridge.InvokeTimeout` (default 30 s) |
| `HandlerError` | The handler threw an exception; `err.message` is the exception message |
| `OriginNotAllowed` | The page's origin is not in `Bridge.AllowedOrigins` |
| your code | The handler threw `BridgeException(code, message)` |

Calls still running when the page navigates away are cancelled through the handler's `CancellationToken`.
Only the exception message reaches the page; set `webView.Bridge.IncludeExceptionDetails = true` while debugging to get the full text in `err.details`.

For trimming and Native AOT, every method has an overload that takes a `JsonTypeInfo<T>` from a `JsonSerializerContext`, and `RegisterRawHandler` works on JSON text.

### Calling page functions from C#

```csharp
int total = await webView.InvokeJavaScriptAsync<int>("cart.getTotal");
await webView.InvokeJavaScriptAsync("app.showToast", "Saved", 3000);

// Trimming/AOT: arguments as a JSON array, result through a JsonSerializerContext
User? user = await webView.InvokeJavaScriptAsync("app.getUser", AppJsonContext.Default.User, "[42]");
```

Arguments are passed as JSON data, never concatenated into the script, so quotes and newlines are safe. If the function returns a Promise it is awaited. Errors thrown by the function (or a rejected Promise, or a missing function) raise `JavaScriptException` with the message and `JavaScriptStack`; no answer within `Bridge.InvokeTimeout` raises `TimeoutException`. This works on any page, whatever `AllowedOrigins` says, because the app makes the call.

### Injecting scripts and styles

```csharp
webView.UserScripts.Add(new UserScript("document.documentElement.classList.add('in-app');"));
webView.UserScripts.Add(new UserScript
{
    File = "inject.js",                              // Resources/Raw/inject.js
    InjectionTime = UserScriptInjectionTime.DocumentStart,
    AllowedOrigins = ["https://*.example.com"],      // empty = every page
});
webView.UserStyleSheets.Add(".cookie-banner { display: none !important; }");
```

```xml
<awv:AdvancedWebView.UserScripts>
    <awv:UserScript File="inject.js" InjectionTime="DocumentStart" />
</awv:AdvancedWebView.UserScripts>
```

Scripts run on every page load; changes apply from the next load. `DocumentStart` scripts run before the page's own scripts, `DocumentEnd` scripts (the default) when the DOM is ready. `MainFrameOnly` (default `true`) keeps a script out of iframes. A script restricted with `AllowedOrigins` is wrapped in an `if` block: `var` and functions stay global, top-level `let`/`const` become block-scoped.

### TypeScript

Web developers get autocompletion and type checking for `window.AdvancedWebView` from [`typescript/advancedwebview.d.ts`](typescript/advancedwebview.d.ts). Copy the file into the web project, inside a folder covered by `include` in `tsconfig.json`, or reference it from one file:

```ts
/// <reference path="./advancedwebview.d.ts" />
```

```ts
interface User { id: number; name: string; }

const user = await AdvancedWebView.invoke<User>("getUser", { id: 1 });
AdvancedWebView.addEventListener<{ count: number }>("message", e => console.log(e.data.count));

try {
  await AdvancedWebView.invoke("missing");
} catch (e) {
  const err = e as AdvancedWebViewError; // err.code: "MethodNotFound", "Timeout", ... or your BridgeException code
}
```

The file only declares types (the app injects the bridge), so there is nothing to import at run time. The folder [`typescript/`](typescript) is also ready to be published on npm as `@mafesoft/advancedwebview-types`, but the package is not on npm yet. `invoke<T>` and the message listeners trust the type you give them: it is not checked against the C# side.

### Notes

- Android needs an Android System WebView that supports `WebMessageListener` (any reasonably recent version); otherwise the bridge is disabled and a warning is logged. On WebViews without document-start scripts the bridge is injected when the page finishes loading: page scripts should wait for `AdvancedWebView.ready` or the `advancedwebviewready` event.

## Debugging the page

Enable `IsInspectable`, in debug builds only:

```csharp
#if DEBUG
webView.IsInspectable = true;
#endif
```

- **Android:** connect the device with USB debugging on (or start the emulator), open `chrome://inspect` in Chrome on your computer, and choose the page under the app's name. The setting is global to the app: debugging stays on for every web view while at least one `AdvancedWebView` with `IsInspectable` is on screen.
- **iOS 16.4 or later:** on the device, turn on *Settings > Safari > Advanced > Web Inspector*. On the Mac, turn on *Safari > Settings > Advanced > Show features for web developers*, connect the device (or start the simulator), and choose the page in Safari's *Develop* menu. On earlier iOS versions, only debug builds can be inspected, and `IsInspectable` has no effect.
- **Windows:** press F12 (or Ctrl+Shift+I) in the web view to open the Edge DevTools, or right-click and choose *Inspect*.

## Sample app

[`samples/AdvancedWebView.Sample`](samples/AdvancedWebView.Sample) has two tabs:

- **Browser**: page title, URL and progress bar (`Title`, `CurrentUrl`, `Progress`, `IsLoading`), a find bar (`FindAsync`, `FindNext`, `FindPrevious`, `ClearFind`), pull to refresh (`RefreshView`), switches for the properties (including `IsInspectable`, `FullscreenEnabled` and the display options), cache mode and new-window pickers, a downloads picker, switches for `InternalHosts` and `ErrorPageHtml`, a `ContextMenuEnabled` switch and an "App menu" switch that replaces the menu with an action sheet (`ContextMenuRequested`), `ClearCache()`, `LoadUrl` with headers (also a page that loads a URL with them) and `PostUrlAsync` (against httpbin.org, which echoes the request), the cookie API (set, read, copy to `HttpClient`) and `ClearWebsiteDataAsync`, screenshots of the page on screen and of the whole page (`CaptureAsync`), PDF export and printing (`ExportPdfAsync`, `PrintAsync`), URL blocking in `Navigating`, `EvaluateJavaScriptAsync`, and a local test page for `alert()`, `confirm()`, `prompt()` and `beforeunload` (platform dialogs, or the app's own with the "Dialogs in app" switch), downloads (PDF, ZIP, `data:` and `blob:`), file upload (single, multiple, PDF only, camera), permissions (`getUserMedia`, geolocation; picker and "Ask in app" switch), fullscreen (video and `requestFullscreen`), a `target="_blank"` link, `window.open()`, load failures (HTTP 404 and 500, unknown host, expired certificate, timeout), external links (`tel:`, `mailto:`, `geo:`, `intent://`), `document.title` changes and `history.pushState`, and an **app://** button that loads a page with its style sheet, script and image from the app package through `CustomSchemes` and `WebResourceRequested`, and sends a bridge message from it.
- **Bridge**: messages both ways, handlers with results and error codes, `InvokeJavaScriptAsync` (plain, Promise, error), a user style sheet, and a user script on example.com that shows the bridge blocked or allowed by `AllowedOrigins`.

```shell
dotnet build samples/AdvancedWebView.Sample -t:Run -f net10.0-android
dotnet build samples/AdvancedWebView.Sample -t:Run -f net10.0-maccatalyst  # on a Mac
dotnet build samples/AdvancedWebView.Sample -t:Run -f net10.0-windows10.0.19041.0  # on Windows
```

## Tests

The bridge core and its JavaScript side are tested end to end without a device: the script runs in [Jint](https://github.com/sebastienros/jint) and talks to the real C# core.

```shell
dotnet test --project tests/AdvancedWebView.Tests/AdvancedWebView.Tests.csproj
```

## Support

If AdvancedWebView saves you time, you can say thanks with a small donation. It is never required, but it helps me keep the project maintained and up to date.

[![Donate](https://img.shields.io/badge/donate-PayPal-00457C?style=flat-square&logo=paypal&logoColor=white)](https://paypal.me/fmazzant)

A star on GitHub, a bug report or a pull request help too. Thank you!

## License

[MIT](LICENSE)
