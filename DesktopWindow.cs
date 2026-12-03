using System.Diagnostics;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace VehicleInspection;

internal sealed class DesktopWindow : Form
{
    private readonly string _url;
    private readonly bool _forceBrowser;
    private readonly WebView2 _webView = new() { Dock = DockStyle.Fill };
    private readonly Label _loading = new()
    {
        Dock = DockStyle.Fill,
        Text = "جاري تحميل نظام فحص المركبات...",
        TextAlign = ContentAlignment.MiddleCenter,
        Font = new Font("Segoe UI", 16f, FontStyle.Bold),
        ForeColor = Color.FromArgb(13, 148, 136),
        BackColor = Color.FromArgb(241, 245, 249)
    };

    private readonly Panel _fallback = new()
    {
        Dock = DockStyle.Fill,
        Visible = false,
        BackColor = Color.FromArgb(241, 245, 249)
    };

    private bool _webViewReady;

    public DesktopWindow(string url, bool forceBrowser = false)
    {
        _url = url;
        _forceBrowser = forceBrowser;
        Text = "فحص المركبات — Fleet Control";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1100, 720);
        ClientSize = new Size(1440, 900);
        BackColor = Color.FromArgb(241, 245, 249);
        KeyPreview = true;

        BuildFallback();

        Controls.Add(_fallback);
        Controls.Add(_webView);
        Controls.Add(_loading);
        _loading.BringToFront();

        Load += OnLoadAsync;
        KeyDown += OnKeyDown;
    }

    private void BuildFallback()
    {
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(32)
        };
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var title = new Label
        {
            Text = "نظام فحص وتسليم واستلام المركبات",
            Dock = DockStyle.Fill,
            Height = 64,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 20f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 118, 110)
        };

        var text = new Label
        {
            Text = "البرنامج شغال في المتصفح.\n\n" +
                   "الجهاز ده مفيهوش WebView2 Runtime، ففتحت البرنامج على المتصفح الافتراضي. " +
                   "سيب النافذة دي مفتوحة طول ما أنت شغال، ولما تقفلها البرنامج هيتقفل.",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 12f),
            ForeColor = Color.FromArgb(51, 65, 85)
        };

        var buttons = new FlowLayoutPanel
        {
            AutoSize = true,
            Anchor = AnchorStyles.None,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        var open = new Button
        {
            Text = "افتح في المتصفح",
            AutoSize = true,
            Padding = new Padding(18, 8, 18, 8),
            BackColor = Color.FromArgb(13, 148, 136),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        open.FlatAppearance.BorderSize = 0;
        open.Click += (_, _) => OpenInBrowser();

        var close = new Button
        {
            Text = "إغلاق البرنامج",
            AutoSize = true,
            Padding = new Padding(18, 8, 18, 8),
            BackColor = Color.FromArgb(226, 232, 240),
            ForeColor = Color.FromArgb(15, 23, 42),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        close.FlatAppearance.BorderSize = 0;
        close.Click += (_, _) => Close();

        buttons.Controls.Add(open);
        buttons.Controls.Add(close);

        table.Controls.Add(title, 0, 0);
        table.Controls.Add(text, 0, 1);
        table.Controls.Add(buttons, 0, 2);
        _fallback.Controls.Add(table);
    }

    private async void OnLoadAsync(object? sender, EventArgs e)
    {
        if (_forceBrowser || !WebView2Installed())
        {
            ShowBrowserFallback();
            return;
        }

        try
        {
            await _webView.EnsureCoreWebView2Async();

            var core = _webView.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsZoomControlEnabled = true;
            core.Settings.AreBrowserAcceleratorKeysEnabled = true;

            core.NewWindowRequested += (_, args) =>
            {
                args.Handled = true;
                if (Uri.TryCreate(args.Uri, UriKind.Absolute, out var uri) &&
                    (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                {
                    Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
                }
            };

            core.NavigationCompleted += (_, _) => _loading.Visible = false;
            core.NavigationStarting += (_, _) => _loading.Visible = true;

            _webViewReady = true;
            _webView.Source = new Uri(_url);
        }
        catch
        {
            ShowBrowserFallback();
        }
    }

    private static bool WebView2Installed()
    {
        try
        {
            var version = CoreWebView2Environment.GetAvailableBrowserVersionString();
            return !string.IsNullOrWhiteSpace(version);
        }
        catch
        {
            return false;
        }
    }

    private void ShowBrowserFallback()
    {
        _webViewReady = false;
        _loading.Visible = false;
        _webView.Visible = false;
        _fallback.Visible = true;
        _fallback.BringToFront();
        OpenInBrowser();
    }

    private void OpenInBrowser()
    {
        try
        {
            Process.Start(new ProcessStartInfo(_url) { UseShellExecute = true });
        }
        catch
        {
            // مفيش متصفح افتراضي؟ نجرّب Edge الموجود على ويندوز 10/11.
            try
            {
                Process.Start(new ProcessStartInfo("msedge", _url) { UseShellExecute = true });
            }
            catch
            {
                MessageBox.Show(
                    this,
                    "مش قادر أفتح المتصفح. افتح الرابط ده يدويًا:\n\n" + _url,
                    "فحص المركبات",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (!_webViewReady) return;

        if (e.KeyCode == Keys.F5)
        {
            _webView.Reload();
            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.P)
        {
            _webView.CoreWebView2?.ExecuteScriptAsync("window.print();");
            e.Handled = true;
        }
    }
}
