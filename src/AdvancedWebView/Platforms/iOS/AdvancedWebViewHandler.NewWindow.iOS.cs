using Microsoft.Maui.Platform;
using WebKit;

namespace Mafesoft.Maui.Controls.Handlers
{
    // iOS: new windows. Links with target="_blank" reach the navigation delegate (no target frame),
    // window.open reaches the UI delegate (CreateWebView). Both are subclasses of MAUI's delegates.
    public partial class AdvancedWebViewHandler
    {
        AdvancedUIDelegate? uiDelegate;

        // Mapped to the "WKUIDelegate" key of the MAUI mapper, replacing MAUI's own mapping.
        static void MapAdvancedUIDelegate(AdvancedWebViewHandler handler, AdvancedWebView view) =>
            handler.PlatformView.UIDelegate = handler.uiDelegate ??= new AdvancedUIDelegate(handler);

        void OpenNewWindow(WKWebView webView, WKNavigationAction action)
        {
            var url = action.Request.Url?.AbsoluteString;
            if (Advanced is not { } view || !AdvancedWebView.IsNewWindowUrl(url))
                return;

            // WebKit does not expose the user gesture of window.open. With JavaScriptCanOpenWindowsAutomatically off,
            // it only lets window.open through during a user action.
            var isUserGesture = action.NavigationType == WKNavigationType.LinkActivated || !view.JavaScriptCanOpenWindowsAutomatically;

            // LoadRequest goes through DecidePolicy, where MAUI raises Navigating. Reusing the request keeps a form's POST body.
            if (view.OnNewWindowRequested(url!, isUserGesture))
                webView.LoadRequest(action.Request);
        }

        // Other part: AdvancedWebViewHandler.Errors.iOS.cs (load failures, HTTP errors, certificates).
        sealed partial class AdvancedNavigationDelegate : MauiWebViewNavigationDelegate
        {
            readonly WeakReference<AdvancedWebViewHandler> handler;

            public AdvancedNavigationDelegate(AdvancedWebViewHandler handler) : base(handler) =>
                this.handler = new WeakReference<AdvancedWebViewHandler>(handler);

            public override void DecidePolicy(WKWebView webView, WKNavigationAction navigationAction, Action<WKNavigationActionPolicy> decisionHandler)
            {
                // A link with the download attribute: DownloadRequested instead of a navigation.
                if (handler.TryGetTarget(out var downloader) && downloader.TryStartDownload(navigationAction))
                {
                    decisionHandler(WKNavigationActionPolicy.Cancel);
                    return;
                }

                // No target frame: the page asked for a new window. MAUI would load it in this view; decide here instead.
                if (navigationAction.TargetFrame is null && handler.TryGetTarget(out var owner))
                {
                    decisionHandler(WKNavigationActionPolicy.Cancel);
                    owner.OpenNewWindow(webView, navigationAction);
                    return;
                }

                // #83: the request loaded again without leaked LoadUrl headers. MAUI already raised Navigating for this
                // URL and the app allowed it, so MAUI is not asked again. The headers are still checked: if WebKit keeps
                // sending them, CheckLeakedHeaders stops the load instead of retrying forever.
                if (navigationAction.TargetFrame?.MainFrame == true && handler.TryGetTarget(out var retrier) &&
                    retrier.RequestHeaders.TryConsumeRetry(navigationAction.Request.Url?.AbsoluteString))
                {
                    if (retrier.CheckLeakedHeaders(navigationAction.Request) is { Cancel: true } recheck)
                    {
                        decisionHandler(WKNavigationActionPolicy.Cancel);
                        if (recheck.Retry is { } clean)
                            webView.LoadRequest(clean);
                    }
                    else
                    {
                        decisionHandler(WKNavigationActionPolicy.Allow);
                    }
                    return;
                }

                // #87: whether this is the LoadUrl request (or one of its redirects), read before Navigating, which can
                // start another load.
                var isMainFrame = navigationAction.TargetFrame?.MainFrame ?? true;
                var headerScope = isMainFrame && handler.TryGetTarget(out var loader) ? loader.FindLoadUrlRequest(navigationAction.Request) : null;

                // MAUI raises Navigating and decides first; a navigation it allows may still leave the app
                // (tel:, mailto:, hosts outside InternalHosts). Launcher also opens universal links in their app.
                base.DecidePolicy(webView, navigationAction, policy =>
                {
                    var target = handler.TryGetTarget(out var decider) ? decider : null;
                    if (policy == WKNavigationActionPolicy.Allow && target?.Advanced is { } view &&
                        view.TryOpenExternalLink(navigationAction.Request.Url?.AbsoluteString, isMainFrame))
                    {
                        policy = WKNavigationActionPolicy.Cancel;
                    }

                    // #87: a cancelled LoadUrl request leaves no headers for a later link, reload or redirect; a link or
                    // script navigation that goes ahead replaces it.
                    if (isMainFrame)
                        target?.RequestHeaders.OnTopLevelRequestDecided(headerScope, policy != WKNavigationActionPolicy.Allow);

                    // #60: LoadUrl headers on their way to another origin (a redirect, or a reload or back navigation
                    // of a redirected page). The request is loaded again without them.
                    if (policy == WKNavigationActionPolicy.Allow && isMainFrame && target?.Advanced is not null &&
                        target.CheckLeakedHeaders(navigationAction.Request) is { Cancel: true } check)
                    {
                        decisionHandler(WKNavigationActionPolicy.Cancel);
                        if (check.Retry is { } clean)
                            webView.LoadRequest(clean);
                        return;
                    }

                    decisionHandler(policy);
                });
            }
        }

        sealed class AdvancedUIDelegate : MauiWebViewUIDelegate
        {
            readonly WeakReference<AdvancedWebViewHandler> handler;

            public AdvancedUIDelegate(AdvancedWebViewHandler handler) : base(handler) =>
                this.handler = new WeakReference<AdvancedWebViewHandler>(handler);

            // getUserMedia: PermissionRequested decides between WebKit's dialog (Prompt), Grant and Deny.
            public override void RequestMediaCapturePermission(WKWebView webView, WKSecurityOrigin origin, WKFrameInfo frame, WKMediaCaptureType type, Action<WKPermissionDecision> decisionHandler)
            {
                if (handler.TryGetTarget(out var owner))
                    owner.RequestMediaCapturePermission(origin, type, decisionHandler);
                else
                    decisionHandler(WKPermissionDecision.Prompt);
            }

            // Long-press menu of links and images (#57): nil shows no menu. Otherwise MAUI's base (its own context menu, if any).
            public override void SetContextMenuConfiguration(WKWebView webView, WKContextMenuElementInfo elementInfo, Action<UIKit.UIContextMenuConfiguration> completionHandler)
            {
                if (handler.TryGetTarget(out var owner) && owner.SuppressContextMenu(elementInfo))
                    completionHandler(null!);
                else
                    base.SetContextMenuConfiguration(webView, elementInfo, completionHandler);
            }

            // alert, confirm and prompt (#56): JavaScriptDialogRequested, or MAUI's alert controller without a handler.
            public override void RunJavaScriptAlertPanel(WKWebView webView, string message, WKFrameInfo frame, Action completionHandler)
            {
                if (!handler.TryGetTarget(out var owner) ||
                    !owner.ShowJavaScriptDialog(JavaScriptDialogKind.Alert, message, null, frame, _ => completionHandler()))
                    base.RunJavaScriptAlertPanel(webView, message, frame, completionHandler);
            }

            public override void RunJavaScriptConfirmPanel(WKWebView webView, string message, WKFrameInfo frame, Action<bool> completionHandler)
            {
                if (!handler.TryGetTarget(out var owner) ||
                    !owner.ShowJavaScriptDialog(JavaScriptDialogKind.Confirm, message, null, frame, a => completionHandler(a.Accept)))
                    base.RunJavaScriptConfirmPanel(webView, message, frame, completionHandler);
            }

            // Obsolete in the binding only because its completion handler is not annotated as nullable: null (Cancel) still
            // reaches WebKit as nil, as in MAUI's own override.
#pragma warning disable CS0672, CS0618 // Member overrides obsolete member / obsolete member
            public override void RunJavaScriptTextInputPanel(WKWebView webView, string prompt, string? defaultText, WKFrameInfo frame, Action<string> completionHandler)
#pragma warning restore CS0672, CS0618
            {
                // null tells the page that the prompt was cancelled.
                if (!handler.TryGetTarget(out var owner) ||
                    !owner.ShowJavaScriptDialog(JavaScriptDialogKind.Prompt, prompt, defaultText, frame, a => completionHandler(a.Accept ? a.Text ?? string.Empty : null!)))
#pragma warning disable CS0618
                    base.RunJavaScriptTextInputPanel(webView, prompt, defaultText, frame, completionHandler);
#pragma warning restore CS0618
            }

            // window.open: returning null tells WebKit that no window was created.
            public override WKWebView? CreateWebView(WKWebView webView, WKWebViewConfiguration configuration, WKNavigationAction navigationAction, WKWindowFeatures windowFeatures)
            {
                if (handler.TryGetTarget(out var owner))
                    owner.OpenNewWindow(webView, navigationAction);
                return null;
            }
        }
    }
}
