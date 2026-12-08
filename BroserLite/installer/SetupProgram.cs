using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Instalador do BroserLite")]
[assembly: AssemblyDescription("Instalador Ultra-Leve do Navegador BroserLite")]
[assembly: AssemblyProduct("BroserLite Setup")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]

namespace BroserLiteSetup
{
    internal static class SetupProgram
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private static readonly string[] PayloadFiles = new string[]
        {
            "BroserLite.exe",
            "BroserLite.ico",
            "Microsoft.Web.WebView2.Core.dll",
            "Microsoft.Web.WebView2.WinForms.dll",
            "WebView2Loader.dll"
        };

        public static string DefaultInstallDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs", "BroserLite");
            }
        }

        [STAThread]
        private static void Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args != null && args.Length > 0)
            {
                if (string.Equals(args[0], "--uninstall", StringComparison.OrdinalIgnoreCase))
                {
                    RunUninstall();
                    return;
                }
                if (string.Equals(args[0], "--silent", StringComparison.OrdinalIgnoreCase))
                {
                    PerformInstall(DefaultInstallDir, true, true, false);
                    return;
                }
            }

            Application.Run(new SetupForm(DwmSetWindowAttribute));
        }

        public static void PerformInstall(string installDir, bool desktopShortcut, bool startMenuShortcut, bool launchAfter)
        {
            Directory.CreateDirectory(installDir);
            Assembly asm = Assembly.GetExecutingAssembly();

            foreach (string fileName in PayloadFiles)
            {
                string resName = "payload." + fileName + ".gz";
                using (Stream resStream = asm.GetManifestResourceStream(resName))
                {
                    if (resStream == null)
                        throw new InvalidOperationException("Recurso ausente no instalador: " + resName);

                    string outPath = Path.Combine(installDir, fileName);
                    using (GZipStream gz = new GZipStream(resStream, CompressionMode.Decompress))
                    using (FileStream fs = new FileStream(outPath, FileMode.Create, FileAccess.Write))
                    {
                        gz.CopyTo(fs);
                    }
                }
            }

            // Copy self as Uninstall.exe
            string uninstExe = Path.Combine(installDir, "Uninstall.exe");
            try
            {
                File.Copy( asm.Location, uninstExe, true);
            }
            catch { }

            string mainExe = Path.Combine(installDir, "BroserLite.exe");
            string iconPath = Path.Combine(installDir, "BroserLite.ico");

            if (desktopShortcut)
            {
                string desk = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                CreateShortcut(Path.Combine(desk, "BroserLite.lnk"), mainExe, installDir, iconPath, "Navegador GNOME Ultra-Leve (<200MB RAM)");
            }

            if (startMenuShortcut)
            {
                string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                CreateShortcut(Path.Combine(programs, "BroserLite.lnk"), mainExe, installDir, iconPath, "Navegador GNOME Ultra-Leve (<200MB RAM)");
            }

            // Register in Windows Installed Apps (HKCU - no UAC prompt needed!)
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\BroserLite"))
                {
                    if (key != null)
                    {
                        key.SetValue("DisplayName", "BroserLite (GNOME Ultra-Light Browser)");
                        key.SetValue("DisplayIcon", mainExe);
                        key.SetValue("DisplayVersion", "2.0.0");
                        key.SetValue("Publisher", "BroserLite");
                        key.SetValue("InstallLocation", installDir);
                        key.SetValue("UninstallString", "\"" + uninstExe + "\" --uninstall");
                        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                        key.SetValue("EstimatedSize", 980, RegistryValueKind.DWord); // ~980 KB!
                    }
                }
            }
            catch { }

            if (launchAfter)
            {
                Process.Start(new ProcessStartInfo(mainExe) { WorkingDirectory = installDir });
            }
        }

        private static void CreateShortcut(string lnkPath, string targetExe, string workDir, string iconPath, string desc)
        {
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;
                object shell = Activator.CreateInstance(shellType);
                object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                Type scType = shortcut.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetExe });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workDir });
                scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { iconPath });
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { desc });
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
            }
            catch { }
        }

        private static void RunUninstall()
        {
            DialogResult dr = MessageBox.Show(
                "Deseja desinstalar o BroserLite do seu computador?",
                "Desinstalar BroserLite",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (dr != DialogResult.Yes)
                return;

            try
            {
                string deskLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "BroserLite.lnk");
                string menuLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "BroserLite.lnk");
                if (File.Exists(deskLnk)) File.Delete(deskLnk);
                if (File.Exists(menuLnk)) File.Delete(menuLnk);

                Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\BroserLite", false);

                string dir = DefaultInstallDir;
                if (Directory.Exists(dir))
                {
                    ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/C timeout /t 2 /nobreak >nul & rmdir /s /q \"" + dir + "\"");
                    psi.CreateNoWindow = true;
                    psi.UseShellExecute = false;
                    Process.Start(psi);
                }

                MessageBox.Show("BroserLite foi removido com sucesso.", "Desinstalado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao remover arquivos: " + ex.Message);
            }
        }
    }

    internal delegate int DwmAttrDelegate(IntPtr hwnd, int attr, ref int val, int size);

    internal class SetupForm : Form
    {
        private CheckBox _cbDesktop;
        private CheckBox _cbStartMenu;
        private CheckBox _cbLaunch;
        private TextBox _txtPath;
        private Button _btnInstall;
        private Label _lblStatus;

        public SetupForm(DwmAttrDelegate dwm)
        {
            this.Text = "Instalador do BroserLite 2.0";
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.ClientSize = new Size(490, 340);
            this.BackColor = Color.FromArgb(30, 30, 30);
            this.ForeColor = Color.FromArgb(246, 245, 244);

            try
            {
                this.Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            }
            catch { }

            this.Shown += (s, e) =>
            {
                try
                {
                    int dark = 1;
                    dwm(this.Handle, 20, ref dark, sizeof(int));
                }
                catch { }
            };

            Label badge = new Label();
            badge.Text = "⚡ INSTALADOR ULTRA-LEVE (< 1 MB NO DISCO)";
            badge.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            badge.ForeColor = Color.FromArgb(53, 132, 228);
            badge.Location = new Point(26, 22);
            badge.AutoSize = true;
            this.Controls.Add(badge);

            Label title = new Label();
            title.Text = "BroserLite — GNOME Edition";
            title.Font = new Font("Segoe UI", 17f, FontStyle.Bold);
            title.ForeColor = Color.White;
            title.Location = new Point(24, 42);
            title.AutoSize = true;
            this.Controls.Add(title);

            Label sub = new Label();
            sub.Text = "Motor nativo otimizado (< 200 MB RAM), YouTube fluido, AdBlock em nível de rede, extensões .user.js e Modo Pânico (Alt+Q).";
            sub.Font = new Font("Segoe UI", 9.2f);
            sub.ForeColor = Color.FromArgb(165, 165, 165);
            sub.Location = new Point(26, 78);
            sub.Size = new Size(438, 40);
            this.Controls.Add(sub);

            Label pathLbl = new Label();
            pathLbl.Text = "Pasta de instalação:";
            pathLbl.Font = new Font("Segoe UI", 8.8f);
            pathLbl.ForeColor = Color.FromArgb(190, 190, 190);
            pathLbl.Location = new Point(26, 126);
            pathLbl.AutoSize = true;
            this.Controls.Add(pathLbl);

            _txtPath = new TextBox();
            _txtPath.Text = SetupProgram.DefaultInstallDir;
            _txtPath.Location = new Point(26, 146);
            _txtPath.Size = new Size(438, 24);
            _txtPath.BackColor = Color.FromArgb(44, 44, 44);
            _txtPath.ForeColor = Color.White;
            _txtPath.BorderStyle = BorderStyle.FixedSingle;
            _txtPath.Font = new Font("Segoe UI", 9f);
            this.Controls.Add(_txtPath);

            _cbDesktop = CreateCheck("Criar atalho na Área de Trabalho", 26, 184, true);
            _cbStartMenu = CreateCheck("Adicionar ao Menu Iniciar e Aplicativos do Windows", 26, 210, true);
            _cbLaunch = CreateCheck("Iniciar o BroserLite imediatamente após instalar", 26, 236, true);

            _lblStatus = new Label();
            _lblStatus.Text = "Pronto para instalar.";
            _lblStatus.Font = new Font("Segoe UI", 8.8f);
            _lblStatus.ForeColor = Color.FromArgb(46, 194, 126);
            _lblStatus.Location = new Point(26, 288);
            _lblStatus.Size = new Size(260, 24);
            this.Controls.Add(_lblStatus);

            _btnInstall = new Button();
            _btnInstall.Text = "Instalar Agora";
            _btnInstall.Location = new Point(314, 278);
            _btnInstall.Size = new Size(150, 38);
            _btnInstall.FlatStyle = FlatStyle.Flat;
            _btnInstall.FlatAppearance.BorderSize = 0;
            _btnInstall.BackColor = Color.FromArgb(53, 132, 228);
            _btnInstall.ForeColor = Color.White;
            _btnInstall.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            _btnInstall.Cursor = Cursors.Hand;
            _btnInstall.Click += OnInstallClick;
            this.Controls.Add(_btnInstall);
        }

        private CheckBox CreateCheck(string text, int x, int y, bool defVal)
        {
            CheckBox cb = new CheckBox();
            cb.Text = text;
            cb.Checked = defVal;
            cb.Location = new Point(x, y);
            cb.Size = new Size(430, 22);
            cb.Font = new Font("Segoe UI", 9.2f);
            cb.ForeColor = Color.FromArgb(235, 235, 235);
            this.Controls.Add(cb);
            return cb;
        }

        private void OnInstallClick(object sender, EventArgs e)
        {
            _btnInstall.Enabled = false;
            _lblStatus.Text = "Instalando arquivos...";
            Application.DoEvents();

            try
            {
                SetupProgram.PerformInstall(
                    _txtPath.Text.Trim(),
                    _cbDesktop.Checked,
                    _cbStartMenu.Checked,
                    _cbLaunch.Checked);

                _lblStatus.Text = "✔ Instalado com sucesso!";
                if (_cbLaunch.Checked)
                {
                    this.Close();
                }
                else
                {
                    MessageBox.Show("BroserLite instalado com sucesso!", "Concluído", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                _btnInstall.Enabled = true;
                _lblStatus.ForeColor = Color.FromArgb(224, 27, 36);
                _lblStatus.Text = "Erro na instalação.";
                MessageBox.Show("Falha ao instalar:\n" + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
