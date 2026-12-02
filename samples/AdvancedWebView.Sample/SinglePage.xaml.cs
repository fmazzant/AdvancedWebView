using Mafesoft.Maui.Controls;

namespace AdvancedWebViewSample;

/// <summary>Shows the JavaScript bridge: messages, handlers, page functions, user scripts and allowed origins.</summary>
public partial class SinglePage : ContentPage
{
	const string HighlightCss = "button { outline: 3px solid #512BD4; outline-offset: 2px; }";


	public SinglePage()
	{
		InitializeComponent();

		webView.HandlerChanged += OnWebViewHandlerChanged;
	}

	void OnWebViewHandlerChanged(object? sender, EventArgs e)
	{
		if (webView.Handler is null)
			return;

		webView.HandlerChanged -= OnWebViewHandlerChanged;
		webView.LoadUrl("https://httpbin.org/headers", new Dictionary<string, string>
		{
			["Authorization"] = "Bearer <token>",
			["X-Sample"] = "AdvancedWebView",
		});
	}

}
