using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace BroserLite
{
    public class BrowserExtension
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Version { get; set; }
        public bool Enabled { get; set; }
        public string Css { get; set; }
        public string Js { get; set; }
        public string ManifestPath { get; set; }
        public bool IsUserScript { get; set; }
    }

    public static class ExtensionManager
    {
        private static string _extensionsDir;
        private static readonly List<BrowserExtension> _cache = new List<BrowserExtension>();

        public static string ExtensionsDirectory
        {
            get
            {
                if (string.IsNullOrEmpty(_extensionsDir))
                {
                    string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                    string parentExt = Path.GetFullPath(Path.Combine(baseDir, "..\\extensions"));
                    if (Directory.Exists(parentExt))
                        _extensionsDir = parentExt;
                    else
                        _extensionsDir = Path.Combine(
                            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                            "BroserLite", "extensions");
                }
                if (!Directory.Exists(_extensionsDir))
                    Directory.CreateDirectory(_extensionsDir);
                return _extensionsDir;
            }
        }

        public static void Initialize()
        {
            string dir = ExtensionsDirectory;

            // Remove old Python prototype toy extensions if still around
            TryDeleteOldToy(Path.Combine(dir, "dark-reader-lite"));
            TryDeleteOldToy(Path.Combine(dir, "focus-mode"));

            EnsureBuiltin(
                dir,
                "youtube-turbo",
                "YouTube Turbo & Eco-RAM",
                "Desativa o canvas Ambient Glow pesado do YouTube (economiza ~60 MB de RAM e GPU).",
                true,
                "#cinematics, ytd-watch-flexy #cinematics-container { display: none !important; }",
                @"(function(){
                    if (location.hostname.indexOf('youtube.com') === -1) return;
                    var obs = new MutationObserver(function(){
                        var c = document.getElementById('cinematics');
                        if (c && c.parentNode) c.parentNode.removeChild(c);
                    });
                    obs.observe(document.documentElement, { childList: true, subtree: true });
                })();"
            );

            EnsureBuiltin(
                dir,
                "anti-clickjack",
                "Escudo Anti-Overlay & Popunder",
                "Remove camadas invisíveis de propaganda sobre players de vídeo.",
                true,
                "",
                @"(function(){
                    document.addEventListener('click', function(e) {
                        var el = e.target;
                        if (!el || !el.style) return;
                        var st = window.getComputedStyle(el);
                        if ((st.position === 'fixed' || st.position === 'absolute') &&
                            parseInt(st.zIndex || '0', 10) > 9000 &&
                            parseFloat(st.opacity || '1') < 0.05 &&
                            el.offsetWidth > window.innerWidth * 0.6) {
                            e.stopPropagation();
                            e.preventDefault();
                            if (el.parentNode) el.parentNode.removeChild(el);
                        }
                    }, true);
                })();"
            );

            EnsureBuiltin(
                dir,
                "eco-lazy-media",
                "Eco-RAM Lazy Images",
                "Carrega imagens fora da tela sob demanda para reduzir uso de memória.",
                true,
                "",
                @"(function(){
                    function optimizeImgs() {
                        var imgs = document.getElementsByTagName('img');
                        for (var i = 0; i < imgs.length; i++) {
                            if (!imgs[i].getAttribute('loading')) imgs[i].setAttribute('loading', 'lazy');
                            if (!imgs[i].getAttribute('decoding')) imgs[i].setAttribute('decoding', 'async');
                        }
                    }
                    document.addEventListener('DOMContentLoaded', optimizeImgs);
                })();"
            );

            EnsureBuiltin(
                dir,
                "smart-dark-mode",
                "Dark Mode Universal",
                "Força tema escuro inteligente em sites claros preservando cores de vídeos e fotos.",
                false,
                @"html { background-color: #181818 !important; filter: invert(0.92) hue-rotate(180deg) !important; }
                  img, video, picture, canvas, iframe, svg { filter: invert(1) hue-rotate(180deg) !important; }",
                ""
            );

            Reload();
        }

        private static void TryDeleteOldToy(string path)
        {
            try
            {
                if (Directory.Exists(path))
                    Directory.Delete(path, true);
            }
            catch { }
        }

        private static void EnsureBuiltin(string root, string id, string name, string desc, bool enabled, string css, string js)
        {
            string folder = Path.Combine(root, id);
            string manifestFile = Path.Combine(folder, "manifest.json");
            if (File.Exists(manifestFile))
                return;

            Directory.CreateDirectory(folder);
            JavaScriptSerializer ser = new JavaScriptSerializer();
            Dictionary<string, object> manifest = new Dictionary<string, object>();
            manifest["id"] = id;
            manifest["name"] = name;
            manifest["description"] = desc;
            manifest["version"] = "1.0";
            manifest["enabled"] = enabled;

            File.WriteAllText(manifestFile, ser.Serialize(manifest), Encoding.UTF8);
            if (!string.IsNullOrEmpty(css))
                File.WriteAllText(Path.Combine(folder, "style.css"), css, Encoding.UTF8);
            if (!string.IsNullOrEmpty(js))
                File.WriteAllText(Path.Combine(folder, "script.js"), js, Encoding.UTF8);
        }

        public static List<BrowserExtension> Reload()
        {
            _cache.Clear();
            string dir = ExtensionsDirectory;
            JavaScriptSerializer ser = new JavaScriptSerializer();

            // 1. Folder extensions
            string[] subdirs = Directory.GetDirectories(dir);
            Array.Sort(subdirs, StringComparer.OrdinalIgnoreCase);
            foreach (string sub in subdirs)
            {
                string manifestPath = Path.Combine(sub, "manifest.json");
                if (!File.Exists(manifestPath))
                    continue;
                try
                {
                    Dictionary<string, object> data = ser.Deserialize<Dictionary<string, object>>(
                        File.ReadAllText(manifestPath, Encoding.UTF8));
                    BrowserExtension ext = new BrowserExtension();
                    ext.Id = data.ContainsKey("id") ? Convert.ToString(data["id"]) : Path.GetFileName(sub);
                    ext.Name = data.ContainsKey("name") ? Convert.ToString(data["name"]) : ext.Id;
                    ext.Description = data.ContainsKey("description") ? Convert.ToString(data["description"]) : "";
                    ext.Version = data.ContainsKey("version") ? Convert.ToString(data["version"]) : "1.0";
                    ext.Enabled = data.ContainsKey("enabled") && Convert.ToBoolean(data["enabled"]);
                    ext.ManifestPath = manifestPath;

                    string cssPath = Path.Combine(sub, "style.css");
                    string jsPath = Path.Combine(sub, "script.js");
                    ext.Css = File.Exists(cssPath) ? File.ReadAllText(cssPath, Encoding.UTF8) : "";
                    ext.Js = File.Exists(jsPath) ? File.ReadAllText(jsPath, Encoding.UTF8) : "";
                    _cache.Add(ext);
                }
                catch { }
            }

            // 2. Standalone Tampermonkey/GreasyFork *.user.js scripts
            string stateFile = Path.Combine(dir, "userscripts_state.json");
            Dictionary<string, bool> usState = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            if (File.Exists(stateFile))
            {
                try { usState = ser.Deserialize<Dictionary<string, bool>>(File.ReadAllText(stateFile, Encoding.UTF8)); }
                catch { }
            }

            string[] userScripts = Directory.GetFiles(dir, "*.user.js");
            foreach (string usPath in userScripts)
            {
                try
                {
                    string code = File.ReadAllText(usPath, Encoding.UTF8);
                    string fileName = Path.GetFileName(usPath);
                    string name = ExtractMeta(code, "name") ?? fileName;
                    string desc = ExtractMeta(code, "description") ?? "Userscript (.user.js)";
                    bool en = !usState.ContainsKey(fileName) || usState[fileName];

                    BrowserExtension ext = new BrowserExtension();
                    ext.Id = fileName;
                    ext.Name = name;
                    ext.Description = desc;
                    ext.Version = ExtractMeta(code, "version") ?? "1.0";
                    ext.Enabled = en;
                    ext.Js = code;
                    ext.Css = "";
                    ext.ManifestPath = usPath;
                    ext.IsUserScript = true;
                    _cache.Add(ext);
                }
                catch { }
            }

            return _cache;
        }

        private static string ExtractMeta(string code, string key)
        {
            Match m = Regex.Match(code, @"^\s*//\s*@" + key + @"\s+(.+)$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value.Trim() : null;
        }

        public static List<BrowserExtension> GetExtensions()
        {
            if (_cache.Count == 0)
                Reload();
            return _cache;
        }

        public static void SetEnabled(string id, bool enabled)
        {
            JavaScriptSerializer ser = new JavaScriptSerializer();
            foreach (BrowserExtension ext in _cache)
            {
                if (string.Equals(ext.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    ext.Enabled = enabled;
                    if (!ext.IsUserScript && File.Exists(ext.ManifestPath))
                    {
                        try
                        {
                            Dictionary<string, object> data = ser.Deserialize<Dictionary<string, object>>(
                                File.ReadAllText(ext.ManifestPath, Encoding.UTF8));
                            data["enabled"] = enabled;
                            File.WriteAllText(ext.ManifestPath, ser.Serialize(data), Encoding.UTF8);
                        }
                        catch { }
                    }
                    else if (ext.IsUserScript)
                    {
                        string stateFile = Path.Combine(ExtensionsDirectory, "userscripts_state.json");
                        Dictionary<string, bool> usState = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                        if (File.Exists(stateFile))
                        {
                            try { usState = ser.Deserialize<Dictionary<string, bool>>(File.ReadAllText(stateFile, Encoding.UTF8)); }
                            catch { }
                        }
                        usState[ext.Id] = enabled;
                        File.WriteAllText(stateFile, ser.Serialize(usState), Encoding.UTF8);
                    }
                    break;
                }
            }
        }

        public static string BuildCombinedInjectionScript()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("(function(){");
            sb.AppendLine("  if (location.hostname === 'broser.home') return;");

            foreach (BrowserExtension ext in GetExtensions())
            {
                if (!ext.Enabled)
                    continue;

                if (!string.IsNullOrEmpty(ext.Css))
                {
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    string escapedCss = ser.Serialize(ext.Css);
                    sb.AppendLine("  (function(){");
                    sb.AppendLine("    var apply = function() {");
                    sb.AppendLine("      var r = document.head || document.documentElement;");
                    sb.AppendLine("      if (!r) return false;");
                    sb.AppendLine("      var s = document.createElement('style');");
                    sb.AppendLine("      s.textContent = " + escapedCss + ";");
                    sb.AppendLine("      r.appendChild(s); return true;");
                    sb.AppendLine("    };");
                    sb.AppendLine("    if (!apply()) document.addEventListener('DOMContentLoaded', apply, {once:true});");
                    sb.AppendLine("  })();");
                }

                if (!string.IsNullOrEmpty(ext.Js))
                {
                    sb.AppendLine("  try {");
                    sb.AppendLine(ext.Js);
                    sb.AppendLine("  } catch(e) {}");
                }
            }

            sb.AppendLine("})();");
            return sb.ToString();
        }
    }
}
