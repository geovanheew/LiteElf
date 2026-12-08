using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace BroserLite
{
    public class BrowserTab
    {
        public string Id;
        public string Title;
        public string Url;
        public bool IsPrivate;
        public bool IsLoading;
        public bool IsHibernated;
        public bool IsPlayingAudio;
        public bool IsMuted;
        public bool PrePanicMuted;
        public DateTime LastActiveUtc;
        public WebView2 View;
    }

    public struct AdwaitaPalette
    {
        public Color WindowBg;
        public Color HeaderBg;
        public Color TabBarBg;
        public Color TabActiveBg;
        public Color TabHoverBg;
        public Color PillBg;
        public Color PillFocusBorder;
        public Color BtnHoverBg;
        public Color BorderColor;
        public Color TextPrimary;
        public Color TextMuted;
        public Color Accent;
        public Color PrivateBg;
        public Color PrivateAccent;
        public Color Green;
        public Color Amber;
        public Color Red;

        public static AdwaitaPalette Get(bool dark, bool privateActive)
        {
            AdwaitaPalette p = new AdwaitaPalette();
            if (dark)
            {
                p.WindowBg = Color.FromArgb(30, 30, 30);
                p.HeaderBg = privateActive ? Color.FromArgb(38, 24, 48) : Color.FromArgb(36, 36, 36);
                p.TabBarBg = privateActive ? Color.FromArgb(30, 19, 38) : Color.FromArgb(30, 30, 30);
                p.TabActiveBg = privateActive ? Color.FromArgb(62, 36, 78) : Color.FromArgb(52, 52, 52);
                p.TabHoverBg = privateActive ? Color.FromArgb(48, 29, 61) : Color.FromArgb(43, 43, 43);
                p.PillBg = privateActive ? Color.FromArgb(26, 16, 34) : Color.FromArgb(24, 24, 24);
                p.BtnHoverBg = Color.FromArgb(56, 56, 56);
                p.BorderColor = Color.FromArgb(62, 62, 62);
                p.TextPrimary = Color.FromArgb(246, 245, 244);
                p.TextMuted = Color.FromArgb(154, 153, 150);
            }
            else
            {
                p.WindowBg = Color.FromArgb(250, 250, 250);
                p.HeaderBg = privateActive ? Color.FromArgb(238, 226, 246) : Color.FromArgb(235, 235, 235);
                p.TabBarBg = privateActive ? Color.FromArgb(228, 212, 239) : Color.FromArgb(226, 226, 226);
                p.TabActiveBg = Color.FromArgb(255, 255, 255);
                p.TabHoverBg = Color.FromArgb(240, 240, 240);
                p.PillBg = Color.FromArgb(255, 255, 255);
                p.BtnHoverBg = Color.FromArgb(216, 216, 216);
                p.BorderColor = Color.FromArgb(200, 200, 200);
                p.TextPrimary = Color.FromArgb(36, 31, 49);
                p.TextMuted = Color.FromArgb(94, 92, 100);
            }
            p.Accent = Color.FromArgb(53, 132, 228);       // GNOME Adwaita Blue #3584e4
            p.PrivateBg = Color.FromArgb(62, 36, 78);
            p.PrivateAccent = Color.FromArgb(192, 97, 203); // GNOME Purple #c061cb
            p.PillFocusBorder = privateActive ? p.PrivateAccent : p.Accent;
            p.Green = Color.FromArgb(46, 194, 126);         // GNOME Green #2ec27e
            p.Amber = Color.FromArgb(245, 194, 17);
            p.Red = Color.FromArgb(224, 27, 36);            // GNOME Red #e01b24
            return p;
        }
    }

    internal class DoubleBufferedPanel : Panel
    {
        public DoubleBufferedPanel()
        {
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            this.UpdateStyles();
        }
    }

    public class MainForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 0x2;
        private const int WM_NCHITTEST = 0x84;

        private CoreWebView2Environment _env;
        private readonly List<BrowserTab> _tabs = new List<BrowserTab>();
        private BrowserTab _activeTab;

        private bool _isDark = true;
        private bool _isPanicMode = false;
        private bool _isHtmlFullscreen = false;
        private FormWindowState _preFullscreenState = FormWindowState.Normal;
        private Rectangle _preFullscreenBounds;

        private int _currentRamMb = 48;
        private DateTime _lastCmdTime = DateTime.MinValue;
        private string _initialUrl;

        // UI Surfaces
        private DoubleBufferedPanel _headerBar;
        private DoubleBufferedPanel _tabBar;
        private Panel _webContainer;
        private WebView2 _panicView;
        private TextBox _omnibox;
        private bool _omniboxFocused;
        private ToolTip _toolTip;
        private Timer _governorTimer;

        // Headerbar interactive hit regions
        private struct HitButton
        {
            public string Key;
            public Rectangle Bounds;
            public string Tooltip;
        }
        private readonly List<HitButton> _headerButtons = new List<HitButton>();
        private string _hoveredHeaderBtn = null;
        private Rectangle _omniboxPillRect;

        // Tabbar interactive hit regions
        private struct TabHitInfo
        {
            public BrowserTab Tab;
            public Rectangle TabRect;
            public Rectangle CloseRect;
            public Rectangle AudioRect;
        }
        private readonly List<TabHitInfo> _tabHits = new List<TabHitInfo>();
        private Rectangle _newTabBtnRect;
        private int _hoveredTabIdx = -1;
        private bool _hoveredTabClose = false;
        private bool _hoveredNewTab = false;

        // Active Popover
        private Form _activePopover;

        public MainForm(string initialUrl)
        {
            _initialUrl = initialUrl;

            this.Text = "BroserLite";
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Size = new Size(1200, 780);
            this.MinimumSize = new Size(720, 480);
            this.Padding = new Padding(4);
            this.KeyPreview = true;
            this.DoubleBuffered = true;
            this.Icon = IconGenerator.CreateRuntimeIcon();

            _toolTip = new ToolTip();
            _toolTip.InitialDelay = 350;

            BuildChromeLayout();

            this.Shown += async (s, e) =>
            {
                ApplyWindows11DwmAttributes();
                UpdateMaximizedBounds();
                await InitializeEngineAsync();
            };

            this.Move += (s, e) => UpdateMaximizedBounds();
            this.Resize += (s, e) =>
            {
                if (_isHtmlFullscreen)
                    return;
                this.Padding = (this.WindowState == FormWindowState.Maximized) ? new Padding(0) : new Padding(4);
                LayoutHeaderControls();
                _headerBar.Invalidate();
                _tabBar.Invalidate();
                this.Invalidate();
            };
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= 0x00020000; // WS_MINIMIZEBOX (enables taskbar click minimize/restore)
                cp.Style |= 0x00080000; // WS_SYSMENU
                return cp;
            }
        }

        private void ApplyWindows11DwmAttributes()
        {
            try
            {
                int dark = _isDark ? 1 : 0;
                DwmSetWindowAttribute(this.Handle, 20, ref dark, sizeof(int)); // DWMWA_USE_IMMERSIVE_DARK_MODE
                int round = (this.WindowState == FormWindowState.Maximized || _isHtmlFullscreen) ? 1 : 2; // DWMWCP_ROUND = 2
                DwmSetWindowAttribute(this.Handle, 33, ref round, sizeof(int)); // DWMWA_WINDOW_CORNER_PREFERENCE
            }
            catch { }
        }

        private void UpdateMaximizedBounds()
        {
            if (!_isHtmlFullscreen && this.IsHandleCreated)
            {
                Screen scr = Screen.FromHandle(this.Handle);
                this.MaximizedBounds = scr.WorkingArea;
            }
        }

        private AdwaitaPalette Palette
        {
            get
            {
                bool priv = (_activeTab != null && _activeTab.IsPrivate && !_isPanicMode);
                return AdwaitaPalette.Get(_isDark, priv);
            }
        }

        private void BuildChromeLayout()
        {
            _webContainer = new Panel();
            _webContainer.Dock = DockStyle.Fill;
            _webContainer.BackColor = Color.FromArgb(30, 30, 30);

            _tabBar = new DoubleBufferedPanel();
            _tabBar.Dock = DockStyle.Top;
            _tabBar.Height = 38;
            _tabBar.Paint += OnPaintTabBar;
            _tabBar.MouseMove += OnTabBarMouseMove;
            _tabBar.MouseLeave += (s, e) =>
            {
                _hoveredTabIdx = -1;
                _hoveredNewTab = false;
                _hoveredTabClose = false;
                _tabBar.Invalidate();
            };
            _tabBar.MouseDown += OnTabBarMouseDown;
            _tabBar.MouseDoubleClick += (s, e) =>
            {
                if (HitTestTabBarEmpty(e.Location))
                    ToggleMaximize();
            };

            _headerBar = new DoubleBufferedPanel();
            _headerBar.Dock = DockStyle.Top;
            _headerBar.Height = 50;
            _headerBar.Paint += OnPaintHeaderBar;
            _headerBar.MouseMove += OnHeaderMouseMove;
            _headerBar.MouseLeave += (s, e) =>
            {
                _hoveredHeaderBtn = null;
                _headerBar.Cursor = Cursors.Default;
                _headerBar.Invalidate();
            };
            _headerBar.MouseDown += OnHeaderMouseDown;
            _headerBar.MouseDoubleClick += (s, e) =>
            {
                if (GetHeaderButtonAt(e.Location) == null && !_omniboxPillRect.Contains(e.Location))
                    ToggleMaximize();
            };

            _omnibox = new TextBox();
            _omnibox.BorderStyle = BorderStyle.None;
            _omnibox.Font = new Font("Segoe UI", 10.2f, FontStyle.Regular);
            _omnibox.GotFocus += (s, e) =>
            {
                _omniboxFocused = true;
                _headerBar.Invalidate();
                _omnibox.SelectAll();
            };
            _omnibox.LostFocus += (s, e) =>
            {
                _omniboxFocused = false;
                _headerBar.Invalidate();
            };
            _omnibox.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    NavigateActiveTab(_omnibox.Text);
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    e.SuppressKeyPress = true;
                    RefreshOmniboxFromTab();
                    if (_activeTab != null && _activeTab.View != null)
                        _activeTab.View.Focus();
                }
            };
            _headerBar.Controls.Add(_omnibox);

            this.Controls.Add(_webContainer);
            this.Controls.Add(_tabBar);
            this.Controls.Add(_headerBar);

            ApplyThemeColors();
            LayoutHeaderControls();
        }

        private void ApplyThemeColors()
        {
            AdwaitaPalette p = Palette;
            this.BackColor = p.BorderColor;
            _headerBar.BackColor = p.HeaderBg;
            _tabBar.BackColor = p.TabBarBg;
            _webContainer.BackColor = p.WindowBg;
            _omnibox.BackColor = p.PillBg;
            _omnibox.ForeColor = p.TextPrimary;
            ApplyWindows11DwmAttributes();
            _headerBar.Invalidate();
            _tabBar.Invalidate();
            this.Invalidate();
        }

        private void LayoutHeaderControls()
        {
            if (_headerBar == null)
                return;

            _headerButtons.Clear();
            int w = _headerBar.Width;
            int h = _headerBar.Height;
            int yBtn = (h - 32) / 2;

            // Left GNOME Navigation Group
            int lx = 10;
            _headerButtons.Add(new HitButton { Key = "back", Bounds = new Rectangle(lx, yBtn, 32, 32), Tooltip = "Voltar (Alt+Seta Esq)" }); lx += 34;
            _headerButtons.Add(new HitButton { Key = "fwd", Bounds = new Rectangle(lx, yBtn, 32, 32), Tooltip = "Avançar (Alt+Seta Dir)" }); lx += 34;
            _headerButtons.Add(new HitButton { Key = "reload", Bounds = new Rectangle(lx, yBtn, 32, 32), Tooltip = "Recarregar (F5 / Ctrl+R)" }); lx += 34;
            _headerButtons.Add(new HitButton { Key = "home", Bounds = new Rectangle(lx, yBtn, 32, 32), Tooltip = "Página Inicial" }); lx += 40;

            // Right GNOME Window Controls & Action Pills
            int rx = w - 10;
            rx -= 30; _headerButtons.Add(new HitButton { Key = "close", Bounds = new Rectangle(rx, yBtn + 2, 28, 28), Tooltip = "Fechar" });
            rx -= 32; _headerButtons.Add(new HitButton { Key = "max", Bounds = new Rectangle(rx, yBtn + 2, 28, 28), Tooltip = "Maximizar / Restaurar" });
            rx -= 36; _headerButtons.Add(new HitButton { Key = "min", Bounds = new Rectangle(rx, yBtn + 2, 28, 28), Tooltip = "Minimizar" });

            rx -= 36; _headerButtons.Add(new HitButton { Key = "theme", Bounds = new Rectangle(rx, yBtn, 32, 32), Tooltip = "Alternar Tema Adwaita Escuro / Claro" });
            rx -= 36; _headerButtons.Add(new HitButton { Key = "ext", Bounds = new Rectangle(rx, yBtn, 32, 32), Tooltip = "Extensões & Userscripts (.user.js)" });
            rx -= 36; _headerButtons.Add(new HitButton { Key = "panic", Bounds = new Rectangle(rx, yBtn, 32, 32), Tooltip = "Modo Pânico / Estudo Instantâneo (Alt+Q)" });
            rx -= 36; _headerButtons.Add(new HitButton { Key = "private", Bounds = new Rectangle(rx, yBtn, 32, 32), Tooltip = "Nova Aba Privada Furtiva (Ctrl+Shift+N)" });

            rx -= 74; _headerButtons.Add(new HitButton { Key = "shield", Bounds = new Rectangle(rx, yBtn + 1, 70, 30), Tooltip = "Escudo AdBlock Nativo em Nível de Rede" });
            rx -= 84; _headerButtons.Add(new HitButton { Key = "ram", Bounds = new Rectangle(rx, yBtn + 1, 80, 30), Tooltip = "EcoGuard RAM — Clique para otimizar e hibernar abas inativas" });

            int pillLeft = lx + 4;
            int pillRight = rx - 10;
            int pillWidth = Math.Max(160, pillRight - pillLeft);
            int maxPillWidth = 680;
            if (pillWidth > maxPillWidth)
            {
                pillLeft += (pillWidth - maxPillWidth) / 2;
                pillWidth = maxPillWidth;
            }

            _omniboxPillRect = new Rectangle(pillLeft, (h - 34) / 2, pillWidth, 34);
            _omnibox.Bounds = new Rectangle(_omniboxPillRect.X + 34, _omniboxPillRect.Y + 7, _omniboxPillRect.Width - 48, 20);
        }

        private async Task InitializeEngineAsync()
        {
            ExtensionManager.Initialize();

            string appBase = AppDomain.CurrentDomain.BaseDirectory;
            try
            {
                if (File.Exists(Path.Combine(appBase, "WebView2Loader.dll")))
                    CoreWebView2Environment.SetLoaderDllFolderPath(appBase);
            }
            catch { }

            string userDataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BroserLite", "UserData");
            Directory.CreateDirectory(userDataDir);

            CoreWebView2EnvironmentOptions opts = new CoreWebView2EnvironmentOptions(RamGovernor.GetOptimalBrowserArguments());
            _env = await CoreWebView2Environment.CreateAsync(null, userDataDir, opts);

            string startTarget = string.IsNullOrEmpty(_initialUrl) ? "https://broser.home/" : NormalizeUrl(_initialUrl);
            await CreateNewTabAsync(startTarget, false, true);

            _governorTimer = new Timer();
            _governorTimer.Interval = 3000;
            _governorTimer.Tick += OnGovernorTick;
            _governorTimer.Start();

            UpdateRamMetric(true);
        }

        private async void OnGovernorTick(object sender, EventArgs e)
        {
            if (_env == null)
                return;

            bool tabVisualChanged = false;
            int inactiveLiveCount = 0;
            BrowserTab oldestInactive = null;

            for (int i = 0; i < _tabs.Count; i++)
            {
                BrowserTab t = _tabs[i];
                if (t.View != null && t.View.CoreWebView2 != null)
                {
                    bool playing = t.View.CoreWebView2.IsDocumentPlayingAudio;
                    bool muted = t.View.CoreWebView2.IsMuted;
                    if (playing != t.IsPlayingAudio || muted != t.IsMuted)
                    {
                        t.IsPlayingAudio = playing;
                        t.IsMuted = muted;
                        tabVisualChanged = true;
                    }

                    // Suspend idle non-audio background tabs after 12s
                    if (t != _activeTab && !playing && !t.IsHibernated)
                    {
                        inactiveLiveCount++;
                        if (oldestInactive == null || t.LastActiveUtc < oldestInactive.LastActiveUtc)
                            oldestInactive = t;

                        double idleSec = (DateTime.UtcNow - t.LastActiveUtc).TotalSeconds;
                        if (idleSec > 12 && !t.View.CoreWebView2.IsSuspended)
                        {
                            try { await t.View.CoreWebView2.TrySuspendAsync(); }
                            catch { }
                        }
                    }
                }
            }

            UpdateRamMetric(false);

            // Auto deep-hibernate oldest background tab if RAM approaches target budget
            if (_currentRamMb > 175 && oldestInactive != null && inactiveLiveCount >= 1)
            {
                HibernateTab(oldestInactive);
                RamGovernor.TrimWorkingSets(_env, true);
                UpdateRamMetric(false);
                tabVisualChanged = true;
            }
            else if (_currentRamMb > RamGovernor.TargetMaxRamMb)
            {
                RamGovernor.TrimWorkingSets(_env, false);
                UpdateRamMetric(false);
            }

            if (tabVisualChanged)
                _tabBar.Invalidate();
        }

        private void UpdateRamMetric(bool forceTrimFirst)
        {
            if (forceTrimFirst)
                RamGovernor.TrimWorkingSets(_env, false);
            _currentRamMb = RamGovernor.MeasureTotalRamMb(_env);
            _headerBar.Invalidate();
        }

        private void HibernateTab(BrowserTab tab)
        {
            if (tab == null || tab == _activeTab || tab.IsHibernated || tab.View == null)
                return;

            try
            {
                if (tab.View.CoreWebView2 != null && !string.IsNullOrEmpty(tab.View.CoreWebView2.Source))
                    tab.Url = tab.View.CoreWebView2.Source;
                _webContainer.Controls.Remove(tab.View);
                tab.View.Dispose();
            }
            catch { }

            tab.View = null;
            tab.IsHibernated = true;
            tab.IsPlayingAudio = false;
            _tabBar.Invalidate();
        }

        private void OptimizeMemoryNow()
        {
            for (int i = 0; i < _tabs.Count; i++)
            {
                BrowserTab t = _tabs[i];
                if (t != _activeTab && !t.IsPlayingAudio && !t.IsHibernated)
                    HibernateTab(t);
            }
            RamGovernor.TrimWorkingSets(_env, true);
            UpdateRamMetric(false);
        }

        public async Task<BrowserTab> CreateNewTabAsync(string url, bool isPrivate, bool makeActive)
        {
            BrowserTab tab = new BrowserTab();
            tab.Id = Guid.NewGuid().ToString("N");
            tab.Title = isPrivate ? "Aba Privada" : "Nova Aba";
            tab.Url = string.IsNullOrEmpty(url) ? "https://broser.home/" : url;
            tab.IsPrivate = isPrivate;
            tab.LastActiveUtc = DateTime.UtcNow;

            _tabs.Add(tab);
            await AttachWebViewToTabAsync(tab);

            if (makeActive)
                SwitchToTab(tab);
            else
                _tabBar.Invalidate();

            return tab;
        }

        private async Task AttachWebViewToTabAsync(BrowserTab tab)
        {
            if (_env == null)
                return;

            WebView2 wv = new WebView2();
            wv.Dock = DockStyle.Fill;
            wv.DefaultBackgroundColor = _isDark ? Color.FromArgb(255, 30, 30, 30) : Color.FromArgb(255, 250, 250, 250);
            wv.Visible = (tab == _activeTab && !_isPanicMode);
            _webContainer.Controls.Add(wv);
            tab.View = wv;
            tab.IsHibernated = false;

            CoreWebView2ControllerOptions ctrlOpts = _env.CreateCoreWebView2ControllerOptions();
            ctrlOpts.IsInPrivateModeEnabled = tab.IsPrivate;
            ctrlOpts.DefaultBackgroundColor = wv.DefaultBackgroundColor;

            await wv.EnsureCoreWebView2Async(_env, ctrlOpts);

            CoreWebView2 core = wv.CoreWebView2;
            core.MemoryUsageTargetLevel = CoreWebView2MemoryUsageTargetLevel.Low;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = true;
            core.Settings.AreDefaultContextMenusEnabled = true;
            core.Settings.AreDevToolsEnabled = true;

            // Virtual Home + Network-Level AdBlocker (skips Media/Font chunks for zero video overhead!)
            core.AddWebResourceRequestedFilter("https://broser.home/*", CoreWebView2WebResourceContext.All);
            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Script);
            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.XmlHttpRequest);
            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Fetch);
            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Document);
            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Image);
            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Ping);
            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.Other);

            core.WebResourceRequested += (s, e) => OnWebResourceRequested(tab, e);

            // Global hotkey forwarder inside web content + AdSkip + Userscript Extensions
            await RegisterScriptsOnCoreAsync(core);

            core.WebMessageReceived += (s, e) =>
            {
                string msg = null;
                try { msg = e.TryGetWebMessageAsString(); } catch { }
                if (!string.IsNullOrEmpty(msg) && msg.StartsWith("cmd:"))
                    HandleAppCommand(msg.Substring(4));
            };

            wv.KeyDown += (s, e) =>
            {
                if (e.Alt && e.KeyCode == Keys.Q) { e.Handled = true; HandleAppCommand("panic"); }
                else if (e.Control && e.Shift && e.KeyCode == Keys.N) { e.Handled = true; HandleAppCommand("new_private"); }
                else if (e.Control && e.KeyCode == Keys.T) { e.Handled = true; HandleAppCommand("new_tab"); }
                else if (e.Control && e.KeyCode == Keys.W) { e.Handled = true; HandleAppCommand("close_tab"); }
                else if (e.Control && e.KeyCode == Keys.L) { e.Handled = true; HandleAppCommand("focus_url"); }
                else if (e.KeyCode == Keys.F11) { e.Handled = true; HandleAppCommand("fullscreen"); }
            };

            core.NavigationStarting += (s, e) =>
            {
                tab.IsLoading = true;
                if (!e.Uri.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                    tab.Url = e.Uri;
                if (tab == _activeTab)
                {
                    RefreshOmniboxFromTab();
                    _headerBar.Invalidate();
                }
                _tabBar.Invalidate();
            };

            core.SourceChanged += (s, e) =>
            {
                tab.Url = core.Source;
                if (tab == _activeTab)
                    RefreshOmniboxFromTab();
            };

            core.NavigationCompleted += (s, e) =>
            {
                tab.IsLoading = false;
                tab.Url = core.Source;
                if (!string.IsNullOrEmpty(core.DocumentTitle))
                    tab.Title = core.DocumentTitle;
                if (tab == _activeTab)
                {
                    RefreshOmniboxFromTab();
                    _headerBar.Invalidate();
                }
                _tabBar.Invalidate();

                // Gentle trim 2s after navigation settles
                Task.Delay(2000).ContinueWith(_ =>
                {
                    if (!this.IsDisposed)
                    {
                        try { this.BeginInvoke(new Action(() => UpdateRamMetric(true))); }
                        catch { }
                    }
                });
            };

            core.DocumentTitleChanged += (s, e) =>
            {
                tab.Title = string.IsNullOrEmpty(core.DocumentTitle) ? tab.Url : core.DocumentTitle;
                if (tab == _activeTab && !_isPanicMode)
                    this.Text = tab.Title + " — BroserLite";
                _tabBar.Invalidate();
            };

            core.IsDocumentPlayingAudioChanged += (s, e) =>
            {
                tab.IsPlayingAudio = core.IsDocumentPlayingAudio;
                _tabBar.Invalidate();
            };

            core.ContainsFullScreenElementChanged += (s, e) =>
            {
                SetHtmlFullscreen(core.ContainsFullScreenElement);
            };

            core.NewWindowRequested += (s, e) =>
            {
                if (AdBlocker.ShouldBlockUrl(e.Uri, tab.Url) || !e.IsUserInitiated)
                {
                    e.Handled = true;
                    _headerBar.Invalidate();
                    return;
                }

                // Allow genuine OAuth popup windows (e.g., Google login) if sized popup
                if (e.Uri.IndexOf("accounts.google.com", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    e.Uri.IndexOf("oauth", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return;
                }

                e.Handled = true;
                var _ = CreateNewTabAsync(e.Uri, tab.IsPrivate, true);
            };

            core.Navigate(tab.Url);
        }

        private async Task RegisterScriptsOnCoreAsync(CoreWebView2 core)
        {
            string hotkeyBridge = @"
(function(){
    window.addEventListener('keydown', function(e) {
        if (!window.chrome || !window.chrome.webview) return;
        if (e.altKey && (e.key === 'q' || e.key === 'Q')) {
            e.preventDefault(); e.stopPropagation();
            window.chrome.webview.postMessage('cmd:panic');
        } else if (e.ctrlKey && e.shiftKey && (e.key === 'n' || e.key === 'N')) {
            e.preventDefault(); window.chrome.webview.postMessage('cmd:new_private');
        } else if (e.ctrlKey && !e.shiftKey && (e.key === 't' || e.key === 'T')) {
            e.preventDefault(); window.chrome.webview.postMessage('cmd:new_tab');
        } else if (e.ctrlKey && !e.shiftKey && (e.key === 'w' || e.key === 'W')) {
            e.preventDefault(); window.chrome.webview.postMessage('cmd:close_tab');
        } else if (e.ctrlKey && !e.shiftKey && (e.key === 'l' || e.key === 'L')) {
            e.preventDefault(); window.chrome.webview.postMessage('cmd:focus_url');
        } else if (e.key === 'F11') {
            e.preventDefault(); window.chrome.webview.postMessage('cmd:fullscreen');
        }
    }, true);
})();";
            await core.AddScriptToExecuteOnDocumentCreatedAsync(hotkeyBridge);
            await core.AddScriptToExecuteOnDocumentCreatedAsync(AdBlocker.GetDocumentStartScript());
            await core.AddScriptToExecuteOnDocumentCreatedAsync(ExtensionManager.BuildCombinedInjectionScript());
        }

        private void OnWebResourceRequested(BrowserTab tab, CoreWebView2WebResourceRequestedEventArgs e)
        {
            string uri = e.Request.Uri;

            if (uri.StartsWith("https://broser.home", StringComparison.OrdinalIgnoreCase))
            {
                int activeExts = 0;
                foreach (BrowserExtension ext in ExtensionManager.GetExtensions())
                    if (ext.Enabled) activeExts++;

                string html = StartPage.BuildHomeHtml(_isDark, tab.IsPrivate, AdBlocker.BlockedCount, _currentRamMb, activeExts);
                MemoryStream ms = new MemoryStream(Encoding.UTF8.GetBytes(html));
                e.Response = _env.CreateWebResourceResponse(ms, 200, "OK", "Content-Type: text/html; charset=utf-8");
                return;
            }

            if (AdBlocker.ShouldBlockUrl(uri, tab.Url))
            {
                e.Response = _env.CreateWebResourceResponse(Stream.Null, 204, "Blocked", "Content-Type: text/plain");
                if (!this.IsDisposed)
                {
                    try { this.BeginInvoke(new Action(() => _headerBar.Invalidate())); }
                    catch { }
                }
            }
        }

        private async void SwitchToTab(BrowserTab tab)
        {
            if (tab == null)
                return;

            if (_activeTab != null && _activeTab != tab)
            {
                _activeTab.LastActiveUtc = DateTime.UtcNow;
                if (_activeTab.View != null)
                    _activeTab.View.Visible = false;
            }

            _activeTab = tab;
            _activeTab.LastActiveUtc = DateTime.UtcNow;

            if (tab.IsHibernated || tab.View == null)
            {
                await AttachWebViewToTabAsync(tab);
            }

            if (tab.View != null && !_isPanicMode)
            {
                tab.View.Visible = true;
                tab.View.BringToFront();
                tab.View.Focus();
            }

            this.Text = (string.IsNullOrEmpty(tab.Title) ? "BroserLite" : tab.Title + " — BroserLite");
            ApplyThemeColors();
            RefreshOmniboxFromTab();
        }

        private void CloseTab(BrowserTab tab)
        {
            if (tab == null)
                return;

            if (_tabs.Count <= 1)
            {
                NavigateActiveTab("https://broser.home/");
                return;
            }

            int idx = _tabs.IndexOf(tab);
            _tabs.Remove(tab);

            if (tab.View != null)
            {
                try
                {
                    _webContainer.Controls.Remove(tab.View);
                    tab.View.Dispose();
                }
                catch { }
            }

            if (_activeTab == tab)
            {
                int nextIdx = Math.Max(0, Math.Min(idx, _tabs.Count - 1));
                SwitchToTab(_tabs[nextIdx]);
            }
            else
            {
                _tabBar.Invalidate();
            }

            RamGovernor.TrimWorkingSets(_env, false);
        }

        private void RefreshOmniboxFromTab()
        {
            if (_omniboxFocused)
                return;

            if (_isPanicMode)
            {
                _omnibox.Text = "https://pt.wikipedia.org/wiki/Teorema_fundamental_do_calculo";
                return;
            }

            if (_activeTab == null || string.IsNullOrEmpty(_activeTab.Url) ||
                _activeTab.Url.StartsWith("https://broser.home", StringComparison.OrdinalIgnoreCase))
            {
                _omnibox.Text = "";
            }
            else
            {
                _omnibox.Text = _activeTab.Url;
            }
        }

        private static string NormalizeUrl(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return "https://broser.home/";

            string q = raw.Trim();
            if (q.Equals("about:home", StringComparison.OrdinalIgnoreCase) ||
                q.Equals("broser://home", StringComparison.OrdinalIgnoreCase))
                return "https://broser.home/";

            if (q.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                q.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                q.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
                return q;

            if (q.Contains(".") && !q.Contains(" "))
                return "https://" + q;

            return "https://duckduckgo.com/?q=" + Uri.EscapeDataString(q);
        }

        private async void NavigateActiveTab(string input)
        {
            if (_isPanicMode)
                TogglePanicMode();

            if (_activeTab == null)
                return;

            string target = NormalizeUrl(input);
            _activeTab.Url = target;

            if (_activeTab.IsHibernated || _activeTab.View == null)
            {
                await AttachWebViewToTabAsync(_activeTab);
            }
            else if (_activeTab.View.CoreWebView2 != null)
            {
                _activeTab.View.CoreWebView2.Navigate(target);
                _activeTab.View.Focus();
            }
        }

        private async void TogglePanicMode()
        {
            _isPanicMode = !_isPanicMode;

            if (_isPanicMode)
            {
                // Mute and pause all tabs immediately
                foreach (BrowserTab t in _tabs)
                {
                    if (t.View != null)
                    {
                        t.View.Visible = false;
                        if (t.View.CoreWebView2 != null)
                        {
                            t.PrePanicMuted = t.View.CoreWebView2.IsMuted;
                            t.View.CoreWebView2.IsMuted = true;
                            try
                            {
                                var _ = t.View.CoreWebView2.ExecuteScriptAsync(
                                    "document.querySelectorAll('video,audio').forEach(function(m){m.pause();});");
                            }
                            catch { }
                        }
                    }
                }

                _tabBar.Visible = false;
                this.Text = "Teorema Fundamental do Cálculo — Wikipédia";

                if (_panicView == null && _env != null)
                {
                    _panicView = new WebView2();
                    _panicView.Dock = DockStyle.Fill;
                    _webContainer.Controls.Add(_panicView);
                    await _panicView.EnsureCoreWebView2Async(_env);
                    _panicView.CoreWebView2.MemoryUsageTargetLevel = CoreWebView2MemoryUsageTargetLevel.Low;
                    _panicView.CoreWebView2.Settings.IsStatusBarEnabled = false;
                    _panicView.KeyDown += (s, e) =>
                    {
                        if (e.Alt && e.KeyCode == Keys.Q) { e.Handled = true; HandleAppCommand("panic"); }
                    };
                    _panicView.CoreWebView2.NavigateToString(StartPage.BuildPanicStudyHtml());
                }
                if (_panicView != null)
                {
                    _panicView.Visible = true;
                    _panicView.BringToFront();
                    _panicView.Focus();
                }
            }
            else
            {
                if (_panicView != null)
                    _panicView.Visible = false;

                _tabBar.Visible = !_isHtmlFullscreen;
                foreach (BrowserTab t in _tabs)
                {
                    if (t.View != null && t.View.CoreWebView2 != null)
                        t.View.CoreWebView2.IsMuted = t.PrePanicMuted;
                }

                if (_activeTab != null)
                    SwitchToTab(_activeTab);
            }

            ApplyThemeColors();
            RefreshOmniboxFromTab();
        }

        private void SetHtmlFullscreen(bool fullscreen)
        {
            if (_isHtmlFullscreen == fullscreen)
                return;

            _isHtmlFullscreen = fullscreen;
            if (fullscreen)
            {
                _preFullscreenState = this.WindowState;
                _preFullscreenBounds = this.Bounds;
                this.WindowState = FormWindowState.Normal;
                this.Padding = new Padding(0);
                _headerBar.Visible = false;
                _tabBar.Visible = false;
                this.Bounds = Screen.FromHandle(this.Handle).Bounds;
            }
            else
            {
                _headerBar.Visible = true;
                _tabBar.Visible = !_isPanicMode;
                this.Bounds = _preFullscreenBounds;
                this.WindowState = _preFullscreenState;
                this.Padding = (this.WindowState == FormWindowState.Maximized) ? new Padding(0) : new Padding(4);
            }
            ApplyWindows11DwmAttributes();
        }

        private void HandleAppCommand(string cmd)
        {
            if ((DateTime.UtcNow - _lastCmdTime).TotalMilliseconds < 140)
                return;
            _lastCmdTime = DateTime.UtcNow;

            if (cmd == "panic") TogglePanicMode();
            else if (cmd == "new_tab") { var _ = CreateNewTabAsync("https://broser.home/", false, true); }
            else if (cmd == "new_private") { var _ = CreateNewTabAsync("https://broser.home/", true, true); }
            else if (cmd == "close_tab") { if (!_isPanicMode) CloseTab(_activeTab); }
            else if (cmd == "focus_url") { _omnibox.Focus(); _omnibox.SelectAll(); }
            else if (cmd == "fullscreen") SetHtmlFullscreen(!_isHtmlFullscreen);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Alt | Keys.Q)) { HandleAppCommand("panic"); return true; }
            if (keyData == (Keys.Control | Keys.T)) { HandleAppCommand("new_tab"); return true; }
            if (keyData == (Keys.Control | Keys.Shift | Keys.N)) { HandleAppCommand("new_private"); return true; }
            if (keyData == (Keys.Control | Keys.W)) { HandleAppCommand("close_tab"); return true; }
            if (keyData == (Keys.Control | Keys.L)) { HandleAppCommand("focus_url"); return true; }
            if (keyData == Keys.F11) { HandleAppCommand("fullscreen"); return true; }
            if (keyData == Keys.Escape && _isHtmlFullscreen) { SetHtmlFullscreen(false); return true; }
            if (keyData == Keys.F5 || keyData == (Keys.Control | Keys.R))
            {
                if (_activeTab != null && _activeTab.View != null && _activeTab.View.CoreWebView2 != null)
                    _activeTab.View.CoreWebView2.Reload();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ==================== GNOME ADWAITA GDI+ VECTOR RENDERING ====================

        private void OnPaintHeaderBar(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            AdwaitaPalette p = Palette;

            // Subtle bottom divider
            using (Pen div = new Pen(p.BorderColor, 1f))
            {
                g.DrawLine(div, 0, _headerBar.Height - 1, _headerBar.Width, _headerBar.Height - 1);
            }

            // Loading progress line
            if (_activeTab != null && _activeTab.IsLoading && !_isPanicMode)
            {
                using (Pen loadPen = new Pen(p.PillFocusBorder, 2f))
                {
                    g.DrawLine(loadPen, 0, _headerBar.Height - 1, (int)(_headerBar.Width * 0.65f), _headerBar.Height - 1);
                }
            }

            // Pill Omnibox
            using (GraphicsPath pill = IconGenerator.CreateRoundedRect(
                _omniboxPillRect.X, _omniboxPillRect.Y, _omniboxPillRect.Width, _omniboxPillRect.Height, 17f))
            {
                using (SolidBrush fill = new SolidBrush(p.PillBg))
                    g.FillPath(fill, pill);

                Color ringCol = _omniboxFocused ? p.PillFocusBorder : p.BorderColor;
                float ringW = _omniboxFocused ? 2f : 1f;
                using (Pen ring = new Pen(ringCol, ringW))
                    g.DrawPath(ring, pill);
            }

            // Left icon inside Omnibox (SSL Lock or Private Glasses)
            int ix = _omniboxPillRect.X + 12;
            int iy = _omniboxPillRect.Y + 9;
            if (_activeTab != null && _activeTab.IsPrivate && !_isPanicMode)
            {
                using (Pen pp = new Pen(p.PrivateAccent, 1.8f))
                {
                    g.DrawEllipse(pp, ix, iy + 4, 6, 6);
                    g.DrawEllipse(pp, ix + 9, iy + 4, 6, 6);
                    g.DrawLine(pp, ix + 6, iy + 7, ix + 9, iy + 7);
                }
            }
            else
            {
                bool secure = _activeTab == null || string.IsNullOrEmpty(_activeTab.Url) ||
                              _activeTab.Url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
                Color lockCol = secure ? p.Green : p.TextMuted;
                using (Pen lp = new Pen(lockCol, 1.6f))
                {
                    g.DrawArc(lp, ix + 3, iy + 1, 8, 8, 180, 180);
                    g.DrawRectangle(lp, ix + 1, iy + 6, 12, 9);
                }
            }

            // Omnibox placeholder when empty & unfocused
            if (string.IsNullOrEmpty(_omnibox.Text) && !_omniboxFocused)
            {
                using (Font f = new Font("Segoe UI", 9.8f))
                using (SolidBrush b = new SolidBrush(p.TextMuted))
                {
                    g.DrawString("Pesquisar na web ou digitar endereço...", f, b, _omnibox.Left, _omnibox.Top);
                }
            }

            // Header Buttons
            for (int i = 0; i < _headerButtons.Count; i++)
            {
                HitButton hb = _headerButtons[i];
                bool hov = (hb.Key == _hoveredHeaderBtn);
                DrawHeaderButton(g, hb, hov, p);
            }
        }

        private void DrawHeaderButton(Graphics g, HitButton hb, bool hovered, AdwaitaPalette p)
        {
            Rectangle r = hb.Bounds;
            int cx = r.X + r.Width / 2;
            int cy = r.Y + r.Height / 2;

            if (hb.Key == "ram")
            {
                using (GraphicsPath pill = IconGenerator.CreateRoundedRect(r.X, r.Y, r.Width, r.Height, 15f))
                using (SolidBrush bg = new SolidBrush(hovered ? p.BtnHoverBg : p.PillBg))
                using (Pen border = new Pen(p.BorderColor, 1f))
                {
                    g.FillPath(bg, pill);
                    g.DrawPath(border, pill);
                }
                Color dotCol = (_currentRamMb <= 165) ? p.Green : ((_currentRamMb <= 200) ? p.Amber : p.Red);
                using (SolidBrush dot = new SolidBrush(dotCol))
                    g.FillEllipse(dot, r.X + 9, cy - 4, 8, 8);

                using (Font f = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                using (SolidBrush tb = new SolidBrush(p.TextPrimary))
                {
                    g.DrawString(_currentRamMb + " MB", f, tb, r.X + 21, cy - 7);
                }
                return;
            }

            if (hb.Key == "shield")
            {
                using (GraphicsPath pill = IconGenerator.CreateRoundedRect(r.X, r.Y, r.Width, r.Height, 15f))
                using (SolidBrush bg = new SolidBrush(hovered ? p.BtnHoverBg : p.PillBg))
                using (Pen border = new Pen(p.BorderColor, 1f))
                {
                    g.FillPath(bg, pill);
                    g.DrawPath(border, pill);
                }
                Color shCol = AdBlocker.IsEnabled ? p.Green : p.TextMuted;
                using (Pen sp = new Pen(shCol, 1.7f))
                {
                    PointF[] shieldPts = new PointF[]
                    {
                        new PointF(r.X + 14, cy - 6),
                        new PointF(r.X + 20, cy - 4),
                        new PointF(r.X + 19, cy + 2),
                        new PointF(r.X + 14, cy + 6),
                        new PointF(r.X + 9, cy + 2),
                        new PointF(r.X + 8, cy - 4)
                    };
                    g.DrawPolygon(sp, shieldPts);
                }
                string cnt = AdBlocker.BlockedCount > 999 ? "999+" : AdBlocker.BlockedCount.ToString();
                using (Font f = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                using (SolidBrush tb = new SolidBrush(shCol))
                {
                    g.DrawString(cnt, f, tb, r.X + 24, cy - 7);
                }
                return;
            }

            // Window circular buttons vs standard Adwaita 8px rounded buttons
            bool isWinCtrl = (hb.Key == "close" || hb.Key == "max" || hb.Key == "min");
            if (isWinCtrl)
            {
                Color circleBg = hovered
                    ? (hb.Key == "close" ? p.Red : p.BtnHoverBg)
                    : Color.FromArgb(_isDark ? 48 : 215, _isDark ? 48 : 215, _isDark ? 48 : 215);
                using (SolidBrush cb = new SolidBrush(circleBg))
                    g.FillEllipse(cb, r);
            }
            else if (hovered || (hb.Key == "panic" && _isPanicMode))
            {
                Color bgCol = (hb.Key == "panic" && _isPanicMode) ? p.Amber : p.BtnHoverBg;
                using (GraphicsPath bp = IconGenerator.CreateRoundedRect(r.X, r.Y, r.Width, r.Height, 8f))
                using (SolidBrush bb = new SolidBrush(bgCol))
                    g.FillPath(bb, bp);
            }

            bool disabled = false;
            if (hb.Key == "back")
                disabled = (_activeTab == null || _activeTab.View == null || _activeTab.View.CoreWebView2 == null || !_activeTab.View.CoreWebView2.CanGoBack);
            else if (hb.Key == "fwd")
                disabled = (_activeTab == null || _activeTab.View == null || _activeTab.View.CoreWebView2 == null || !_activeTab.View.CoreWebView2.CanGoForward);

            Color ic = disabled ? Color.FromArgb(95, p.TextMuted) : p.TextPrimary;
            if (hb.Key == "close" && hovered) ic = Color.White;
            if (hb.Key == "private") ic = p.PrivateAccent;
            if (hb.Key == "panic" && _isPanicMode) ic = Color.Black;

            using (Pen pen = new Pen(ic, 1.8f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;

                if (hb.Key == "back")
                {
                    g.DrawLines(pen, new Point[] { new Point(cx + 3, cy - 6), new Point(cx - 3, cy), new Point(cx + 3, cy + 6) });
                }
                else if (hb.Key == "fwd")
                {
                    g.DrawLines(pen, new Point[] { new Point(cx - 3, cy - 6), new Point(cx + 3, cy), new Point(cx - 3, cy + 6) });
                }
                else if (hb.Key == "reload")
                {
                    if (_activeTab != null && _activeTab.IsLoading)
                    {
                        g.DrawLine(pen, cx - 5, cy - 5, cx + 5, cy + 5);
                        g.DrawLine(pen, cx + 5, cy - 5, cx - 5, cy + 5);
                    }
                    else
                    {
                        g.DrawArc(pen, cx - 6, cy - 6, 12, 12, 35, 290);
                        g.DrawLines(pen, new Point[] { new Point(cx + 2, cy - 6), new Point(cx + 6, cy - 6), new Point(cx + 6, cy - 2) });
                    }
                }
                else if (hb.Key == "home")
                {
                    g.DrawLines(pen, new Point[] { new Point(cx - 7, cy), new Point(cx, cy - 6), new Point(cx + 7, cy) });
                    g.DrawLines(pen, new Point[] { new Point(cx - 5, cy - 1), new Point(cx - 5, cy + 6), new Point(cx + 5, cy + 6), new Point(cx + 5, cy - 1) });
                }
                else if (hb.Key == "private")
                {
                    g.DrawLine(pen, cx - 8, cy - 2, cx + 8, cy - 2);
                    g.DrawArc(pen, cx - 5, cy - 7, 10, 8, 180, 180);
                    g.DrawEllipse(pen, cx - 7, cy + 1, 6, 5);
                    g.DrawEllipse(pen, cx + 1, cy + 1, 6, 5);
                }
                else if (hb.Key == "panic")
                {
                    // Eye-off stealth icon
                    g.DrawArc(pen, cx - 7, cy - 4, 14, 9, 190, 160);
                    g.DrawArc(pen, cx - 7, cy - 5, 14, 9, 10, 160);
                    g.DrawLine(pen, cx - 6, cy + 6, cx + 6, cy - 6);
                }
                else if (hb.Key == "ext")
                {
                    g.DrawRectangle(pen, cx - 5, cy - 4, 10, 9);
                    g.DrawArc(pen, cx - 2, cy - 7, 4, 4, 180, 180);
                    g.DrawArc(pen, cx + 3, cy - 1, 4, 4, 270, 180);
                }
                else if (hb.Key == "theme")
                {
                    if (_isDark)
                    {
                        g.DrawEllipse(pen, cx - 4, cy - 4, 8, 8);
                        g.DrawLine(pen, cx, cy - 7, cx, cy - 6);
                        g.DrawLine(pen, cx, cy + 6, cx, cy + 7);
                        g.DrawLine(pen, cx - 7, cy, cx - 6, cy);
                        g.DrawLine(pen, cx + 6, cy, cx + 7, cy);
                    }
                    else
                    {
                        g.DrawArc(pen, cx - 5, cy - 5, 10, 10, 45, 250);
                    }
                }
                else if (hb.Key == "min")
                {
                    g.DrawLine(pen, cx - 4, cy, cx + 4, cy);
                }
                else if (hb.Key == "max")
                {
                    g.DrawRectangle(pen, cx - 4, cy - 4, 8, 8);
                }
                else if (hb.Key == "close")
                {
                    g.DrawLine(pen, cx - 4, cy - 4, cx + 4, cy + 4);
                    g.DrawLine(pen, cx + 4, cy - 4, cx - 4, cy + 4);
                }
            }
        }

        private void OnPaintTabBar(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            AdwaitaPalette p = Palette;

            using (Pen div = new Pen(p.BorderColor, 1f))
                g.DrawLine(div, 0, _tabBar.Height - 1, _tabBar.Width, _tabBar.Height - 1);

            _tabHits.Clear();
            if (_tabs.Count == 0)
                return;

            int availW = Math.Max(120, _tabBar.Width - 56);
            int tabW = Math.Min(215, Math.Max(95, availW / _tabs.Count));
            int x = 8;
            int y = 4;
            int th = _tabBar.Height - 8;

            for (int i = 0; i < _tabs.Count; i++)
            {
                BrowserTab t = _tabs[i];
                bool active = (t == _activeTab);
                bool hov = (i == _hoveredTabIdx);

                Rectangle tr = new Rectangle(x, y, tabW - 4, th);
                Rectangle closeR = new Rectangle(tr.Right - 24, tr.Y + (th - 18) / 2, 18, 18);
                bool showAudio = (t.IsPlayingAudio || t.IsMuted);
                Rectangle audioR = showAudio ? new Rectangle(closeR.X - 20, closeR.Y, 18, 18) : Rectangle.Empty;

                _tabHits.Add(new TabHitInfo { Tab = t, TabRect = tr, CloseRect = closeR, AudioRect = audioR });

                if (active || hov)
                {
                    Color fillCol = active
                        ? (t.IsPrivate ? p.PrivateBg : p.TabActiveBg)
                        : p.TabHoverBg;
                    using (GraphicsPath tp = IconGenerator.CreateRoundedRect(tr.X, tr.Y, tr.Width, tr.Height, 8f))
                    {
                        using (SolidBrush fb = new SolidBrush(fillCol))
                            g.FillPath(fb, tp);
                        if (active)
                        {
                            using (Pen bp = new Pen(t.IsPrivate ? p.PrivateAccent : p.BorderColor, 1f))
                                g.DrawPath(bp, tp);
                        }
                    }
                }

                // Tab left indicator dot / status
                int textLeft = tr.X + 10;
                Color dotColor = t.IsPrivate ? p.PrivateAccent : (t.IsHibernated ? p.TextMuted : (t.IsLoading ? p.Accent : p.Green));
                using (SolidBrush db = new SolidBrush(dotColor))
                {
                    if (t.IsHibernated)
                    {
                        using (Pen hp = new Pen(p.TextMuted, 1.4f))
                            g.DrawEllipse(hp, tr.X + 9, tr.Y + th / 2 - 4, 8, 8);
                    }
                    else
                    {
                        g.FillEllipse(db, tr.X + 9, tr.Y + th / 2 - 3, 6, 6);
                    }
                }
                textLeft += 12;

                // Audio indicator button
                if (showAudio)
                {
                    using (Pen ap = new Pen(t.IsMuted ? p.Red : p.Accent, 1.5f))
                    {
                        int ax = audioR.X + 5;
                        int ay = audioR.Y + 9;
                        g.DrawLines(ap, new Point[] { new Point(ax, ay - 2), new Point(ax + 3, ay - 2), new Point(ax + 6, ay - 5), new Point(ax + 6, ay + 5), new Point(ax + 3, ay + 2), new Point(ax, ay + 2), new Point(ax, ay - 2) });
                        if (t.IsMuted)
                            g.DrawLine(ap, ax - 1, ay - 5, ax + 9, ay + 5);
                    }
                }

                // Title
                int textRight = showAudio ? audioR.X - 4 : closeR.X - 4;
                Rectangle textRect = new Rectangle(textLeft, tr.Y, Math.Max(20, textRight - textLeft), tr.Height);
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;

                string displayTitle = t.IsHibernated ? (t.Title + " (Hibernada)") : t.Title;
                using (Font tf = new Font("Segoe UI", 9f, active ? FontStyle.Regular : FontStyle.Regular))
                using (SolidBrush tb = new SolidBrush(active ? p.TextPrimary : p.TextMuted))
                {
                    g.DrawString(displayTitle, tf, tb, textRect, sf);
                }

                // Close 'x'
                if (hov && _hoveredTabClose)
                {
                    using (SolidBrush cb = new SolidBrush(p.BtnHoverBg))
                        g.FillEllipse(cb, closeR);
                }
                using (Pen cp = new Pen(active || hov ? p.TextPrimary : p.TextMuted, 1.5f))
                {
                    int ccx = closeR.X + closeR.Width / 2;
                    int ccy = closeR.Y + closeR.Height / 2;
                    g.DrawLine(cp, ccx - 3, ccy - 3, ccx + 3, ccy + 3);
                    g.DrawLine(cp, ccx + 3, ccy - 3, ccx - 3, ccy + 3);
                }

                x += tabW;
            }

            // '+' New Tab button
            _newTabBtnRect = new Rectangle(x + 2, y + 1, 28, th - 2);
            if (_hoveredNewTab)
            {
                using (GraphicsPath np = IconGenerator.CreateRoundedRect(_newTabBtnRect.X, _newTabBtnRect.Y, _newTabBtnRect.Width, _newTabBtnRect.Height, 7f))
                using (SolidBrush nb = new SolidBrush(p.BtnHoverBg))
                    g.FillPath(nb, np);
            }
            using (Pen pp = new Pen(p.TextPrimary, 1.8f))
            {
                int ncx = _newTabBtnRect.X + _newTabBtnRect.Width / 2;
                int ncy = _newTabBtnRect.Y + _newTabBtnRect.Height / 2;
                g.DrawLine(pp, ncx - 5, ncy, ncx + 5, ncy);
                g.DrawLine(pp, ncx, ncy - 5, ncx, ncy + 5);
            }
        }

        // ==================== MOUSE & POPOVER INTERACTIONS ====================

        private HitButton? GetHeaderButtonAt(Point pt)
        {
            for (int i = 0; i < _headerButtons.Count; i++)
            {
                if (_headerButtons[i].Bounds.Contains(pt))
                    return _headerButtons[i];
            }
            return null;
        }

        private void OnHeaderMouseMove(object sender, MouseEventArgs e)
        {
            HitButton? hb = GetHeaderButtonAt(e.Location);
            string key = hb.HasValue ? hb.Value.Key : null;
            if (key != _hoveredHeaderBtn)
            {
                _hoveredHeaderBtn = key;
                _headerBar.Cursor = (key != null) ? Cursors.Hand : Cursors.Default;
                if (hb.HasValue)
                    _toolTip.SetToolTip(_headerBar, hb.Value.Tooltip);
                else
                    _toolTip.SetToolTip(_headerBar, null);
                _headerBar.Invalidate();
            }
        }

        private void OnHeaderMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            if (_omniboxPillRect.Contains(e.Location))
            {
                _omnibox.Focus();
                return;
            }

            HitButton? hb = GetHeaderButtonAt(e.Location);
            if (!hb.HasValue)
            {
                // Native window drag (enables Windows Aero Snap!)
                ReleaseCapture();
                SendMessage(this.Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
                return;
            }

            string k = hb.Value.Key;
            if (k == "back")
            {
                if (_activeTab != null && _activeTab.View != null && _activeTab.View.CoreWebView2 != null && _activeTab.View.CoreWebView2.CanGoBack)
                    _activeTab.View.CoreWebView2.GoBack();
            }
            else if (k == "fwd")
            {
                if (_activeTab != null && _activeTab.View != null && _activeTab.View.CoreWebView2 != null && _activeTab.View.CoreWebView2.CanGoForward)
                    _activeTab.View.CoreWebView2.GoForward();
            }
            else if (k == "reload")
            {
                if (_activeTab != null && _activeTab.View != null && _activeTab.View.CoreWebView2 != null)
                {
                    if (_activeTab.IsLoading) _activeTab.View.CoreWebView2.Stop();
                    else _activeTab.View.CoreWebView2.Reload();
                }
            }
            else if (k == "home") NavigateActiveTab("https://broser.home/");
            else if (k == "ram") OptimizeMemoryNow();
            else if (k == "shield") ShowShieldPopover(hb.Value.Bounds);
            else if (k == "private") { var _ = CreateNewTabAsync("https://broser.home/", true, true); }
            else if (k == "panic") TogglePanicMode();
            else if (k == "ext") ShowExtensionsPopover(hb.Value.Bounds);
            else if (k == "theme")
            {
                _isDark = !_isDark;
                ApplyThemeColors();
                if (_activeTab != null && _activeTab.Url != null && _activeTab.Url.StartsWith("https://broser.home", StringComparison.OrdinalIgnoreCase))
                {
                    if (_activeTab.View != null && _activeTab.View.CoreWebView2 != null)
                        _activeTab.View.CoreWebView2.Reload();
                }
            }
            else if (k == "min") this.WindowState = FormWindowState.Minimized;
            else if (k == "max") ToggleMaximize();
            else if (k == "close") this.Close();
        }

        private bool HitTestTabBarEmpty(Point pt)
        {
            if (_newTabBtnRect.Contains(pt))
                return false;
            for (int i = 0; i < _tabHits.Count; i++)
                if (_tabHits[i].TabRect.Contains(pt))
                    return false;
            return true;
        }

        private void OnTabBarMouseMove(object sender, MouseEventArgs e)
        {
            int newHov = -1;
            bool closeHov = false;
            for (int i = 0; i < _tabHits.Count; i++)
            {
                if (_tabHits[i].TabRect.Contains(e.Location))
                {
                    newHov = i;
                    closeHov = _tabHits[i].CloseRect.Contains(e.Location);
                    break;
                }
            }
            bool addHov = _newTabBtnRect.Contains(e.Location);
            if (newHov != _hoveredTabIdx || closeHov != _hoveredTabClose || addHov != _hoveredNewTab)
            {
                _hoveredTabIdx = newHov;
                _hoveredTabClose = closeHov;
                _hoveredNewTab = addHov;
                _tabBar.Cursor = (newHov >= 0 || addHov) ? Cursors.Hand : Cursors.Default;
                _tabBar.Invalidate();
            }
        }

        private void OnTabBarMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && _newTabBtnRect.Contains(e.Location))
            {
                bool inheritPriv = (_activeTab != null && _activeTab.IsPrivate);
                var _ = CreateNewTabAsync("https://broser.home/", inheritPriv, true);
                return;
            }

            for (int i = 0; i < _tabHits.Count; i++)
            {
                TabHitInfo hi = _tabHits[i];
                if (hi.TabRect.Contains(e.Location))
                {
                    if (e.Button == MouseButtons.Middle || (e.Button == MouseButtons.Left && hi.CloseRect.Contains(e.Location)))
                    {
                        CloseTab(hi.Tab);
                        return;
                    }
                    if (e.Button == MouseButtons.Left && !hi.AudioRect.IsEmpty && hi.AudioRect.Contains(e.Location))
                    {
                        if (hi.Tab.View != null && hi.Tab.View.CoreWebView2 != null)
                        {
                            hi.Tab.View.CoreWebView2.IsMuted = !hi.Tab.View.CoreWebView2.IsMuted;
                            hi.Tab.IsMuted = hi.Tab.View.CoreWebView2.IsMuted;
                            _tabBar.Invalidate();
                        }
                        return;
                    }
                    if (e.Button == MouseButtons.Left)
                    {
                        SwitchToTab(hi.Tab);
                        return;
                    }
                }
            }

            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(this.Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            }
        }

        private void ShowShieldPopover(Rectangle anchorRect)
        {
            CloseActivePopover();
            AdwaitaPalette p = Palette;

            Form pop = CreateBasePopover(anchorRect, 310, 215, p);

            Label title = new Label();
            title.Text = "🛡 Escudo Nativo BroserLite";
            title.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            title.ForeColor = p.TextPrimary;
            title.Location = new Point(16, 14);
            title.AutoSize = true;
            pop.Controls.Add(title);

            Label stats = new Label();
            stats.Text = string.Format("Anúncios, popups e trackers bloqueados: {0}\nConsumo atual da árvore WebView2: {1} MB",
                AdBlocker.BlockedCount, _currentRamMb);
            stats.Font = new Font("Segoe UI", 9f);
            stats.ForeColor = p.TextMuted;
            stats.Location = new Point(16, 42);
            stats.Size = new Size(278, 42);
            pop.Controls.Add(stats);

            CheckBox toggle = new CheckBox();
            toggle.Text = "Bloqueio em nível de rede + Auto-Skip YouTube";
            toggle.Checked = AdBlocker.IsEnabled;
            toggle.Font = new Font("Segoe UI", 9f);
            toggle.ForeColor = p.TextPrimary;
            toggle.Location = new Point(16, 92);
            toggle.Size = new Size(280, 24);
            toggle.CheckedChanged += (s, e) =>
            {
                AdBlocker.IsEnabled = toggle.Checked;
                _headerBar.Invalidate();
            };
            pop.Controls.Add(toggle);

            Button btnBoost = CreatePopoverButton("⚡ Otimizar RAM & Hibernar Abas Inativas", 16, 126, 278, p);
            btnBoost.Click += (s, e) =>
            {
                OptimizeMemoryNow();
                pop.Close();
            };
            pop.Controls.Add(btnBoost);

            Button btnClear = CreatePopoverButton("🧹 Limpar Cookies & Cache de Navegação", 16, 166, 278, p);
            btnClear.Click += async (s, e) =>
            {
                if (_activeTab != null && _activeTab.View != null && _activeTab.View.CoreWebView2 != null)
                {
                    try { await _activeTab.View.CoreWebView2.Profile.ClearBrowsingDataAsync(); }
                    catch { }
                }
                pop.Close();
            };
            pop.Controls.Add(btnClear);

            pop.Show(this);
        }

        private void ShowExtensionsPopover(Rectangle anchorRect)
        {
            CloseActivePopover();
            AdwaitaPalette p = Palette;
            List<BrowserExtension> exts = ExtensionManager.Reload();

            int height = Math.Min(420, 115 + exts.Count * 54);
            Form pop = CreateBasePopover(anchorRect, 350, height, p);

            Label title = new Label();
            title.Text = "🧩 Extensões & Userscripts (.user.js)";
            title.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            title.ForeColor = p.TextPrimary;
            title.Location = new Point(16, 14);
            title.AutoSize = true;
            pop.Controls.Add(title);

            Panel listPanel = new Panel();
            listPanel.Location = new Point(12, 42);
            listPanel.Size = new Size(326, height - 96);
            listPanel.AutoScroll = true;
            pop.Controls.Add(listPanel);

            int y = 2;
            foreach (BrowserExtension ext in exts)
            {
                BrowserExtension captured = ext;
                CheckBox cb = new CheckBox();
                cb.Text = captured.Name;
                cb.Checked = captured.Enabled;
                cb.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
                cb.ForeColor = p.TextPrimary;
                cb.Location = new Point(6, y);
                cb.Size = new Size(300, 20);
                cb.CheckedChanged += (s, e) =>
                {
                    ExtensionManager.SetEnabled(captured.Id, cb.Checked);
                };
                listPanel.Controls.Add(cb);

                Label desc = new Label();
                desc.Text = captured.Description;
                desc.Font = new Font("Segoe UI", 8.2f);
                desc.ForeColor = p.TextMuted;
                desc.Location = new Point(24, y + 20);
                desc.Size = new Size(288, 28);
                listPanel.Controls.Add(desc);

                y += 52;
            }

            Button btnFolder = CreatePopoverButton("📂 Abrir Pasta extensions\\ (adicionar .user.js)", 16, height - 44, 318, p);
            btnFolder.Click += (s, e) =>
            {
                try { Process.Start("explorer.exe", ExtensionManager.ExtensionsDirectory); }
                catch { }
                pop.Close();
            };
            pop.Controls.Add(btnFolder);

            pop.Show(this);
        }

        private Form CreateBasePopover(Rectangle anchorInHeader, int width, int height, AdwaitaPalette p)
        {
            Form pop = new Form();
            pop.FormBorderStyle = FormBorderStyle.None;
            pop.ShowInTaskbar = false;
            pop.StartPosition = FormStartPosition.Manual;
            pop.Size = new Size(width, height);
            pop.BackColor = p.HeaderBg;

            Point screenPt = _headerBar.PointToScreen(new Point(anchorInHeader.Right - width, anchorInHeader.Bottom + 6));
            Screen scr = Screen.FromControl(this);
            if (screenPt.X + width > scr.WorkingArea.Right - 8)
                screenPt.X = scr.WorkingArea.Right - width - 8;
            if (screenPt.X < scr.WorkingArea.Left + 8)
                screenPt.X = scr.WorkingArea.Left + 8;
            pop.Location = screenPt;

            pop.Paint += (s, e) =>
            {
                using (Pen bp = new Pen(p.BorderColor, 1f))
                    e.Graphics.DrawRectangle(bp, 0, 0, pop.Width - 1, pop.Height - 1);
            };
            pop.Shown += (s, e) =>
            {
                try
                {
                    int round = 2;
                    DwmSetWindowAttribute(pop.Handle, 33, ref round, sizeof(int));
                }
                catch { }
            };
            pop.Deactivate += (s, e) =>
            {
                try { pop.Close(); } catch { }
            };

            _activePopover = pop;
            return pop;
        }

        private Button CreatePopoverButton(string text, int x, int y, int w, AdwaitaPalette p)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, 32);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = p.BorderColor;
            b.FlatAppearance.MouseOverBackColor = p.BtnHoverBg;
            b.BackColor = p.PillBg;
            b.ForeColor = p.TextPrimary;
            b.Font = new Font("Segoe UI", 8.8f);
            b.Cursor = Cursors.Hand;
            return b;
        }

        private void CloseActivePopover()
        {
            if (_activePopover != null && !_activePopover.IsDisposed)
            {
                try { _activePopover.Close(); } catch { }
            }
            _activePopover = null;
        }

        private void ToggleMaximize()
        {
            UpdateMaximizedBounds();
            this.WindowState = (this.WindowState == FormWindowState.Maximized)
                ? FormWindowState.Normal
                : FormWindowState.Maximized;
            ApplyWindows11DwmAttributes();
        }

        // 8-way resize hit-test on outer 5px frame
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_NCHITTEST && this.WindowState == FormWindowState.Normal && !_isHtmlFullscreen)
            {
                base.WndProc(ref m);
                if ((int)m.Result == 1) // HTCLIENT
                {
                    long lp = m.LParam.ToInt64();
                    int sx = (short)(lp & 0xFFFF);
                    int sy = (short)((lp >> 16) & 0xFFFF);
                    Point pt = this.PointToClient(new Point(sx, sy));
                    int grip = 6;
                    bool left = pt.X < grip;
                    bool right = pt.X >= this.ClientSize.Width - grip;
                    bool top = pt.Y < grip;
                    bool bottom = pt.Y >= this.ClientSize.Height - grip;

                    if (left && top) m.Result = (IntPtr)13;      // HTTOPLEFT
                    else if (right && top) m.Result = (IntPtr)14;// HTTOPRIGHT
                    else if (left && bottom) m.Result = (IntPtr)16; // HTBOTTOMLEFT
                    else if (right && bottom) m.Result = (IntPtr)17;// HTBOTTOMRIGHT
                    else if (left) m.Result = (IntPtr)10;        // HTLEFT
                    else if (right) m.Result = (IntPtr)11;       // HTRIGHT
                    else if (top) m.Result = (IntPtr)12;         // HTTOP
                    else if (bottom) m.Result = (IntPtr)15;      // HTBOTTOM
                }
                return;
            }
            base.WndProc(ref m);
        }
    }
}
