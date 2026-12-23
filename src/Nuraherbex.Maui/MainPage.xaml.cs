using Microsoft.AspNetCore.Components.WebView;

namespace Nuraherbex.Maui;

public partial class MainPage : ContentPage
{
	private static readonly HashSet<string> ExternalSchemes = new(StringComparer.OrdinalIgnoreCase)
	{
		"upi", "tez", "phonepe", "paytmmp", "whatsapp", "mailto", "tel", "sms"
	};

	public MainPage()
	{
		InitializeComponent();
		blazorWebView.UrlLoading += OnUrlLoading;
	}

	private void OnUrlLoading(object? sender, UrlLoadingEventArgs e)
	{
		var scheme = e.Url.Scheme;
		if (ExternalSchemes.Contains(scheme) ||
		    (e.Url.Host.Contains("wa.me", StringComparison.OrdinalIgnoreCase)))
		{
			e.UrlLoadingStrategy = UrlLoadingStrategy.CancelLoad;
			MainThread.BeginInvokeOnMainThread(async () =>
			{
				try { await Launcher.Default.TryOpenAsync(e.Url); } catch { }
			});
			return;
		}

		// Keep hosted PayU checkout pages inside the WebView so form POST & 3DS redirects complete smoothly.
		if (e.Url.Host.EndsWith("payu.in", StringComparison.OrdinalIgnoreCase))
		{
			e.UrlLoadingStrategy = UrlLoadingStrategy.OpenInWebView;
		}
	}
}
