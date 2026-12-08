using System;

namespace BroserLite
{
    public static class StartPage
    {
        public static string BuildHomeHtml(bool isDark, bool isPrivate, long blockedAds, int currentRamMb, int activeExts)
        {
            string bg = isPrivate ? "#1a1221" : (isDark ? "#1e1e1e" : "#f6f5f4");
            string card = isPrivate ? "#281c33" : (isDark ? "#2a2a2a" : "#ffffff");
            string cardHover = isPrivate ? "#352544" : (isDark ? "#343434" : "#efefef");
            string border = isPrivate ? "rgba(192,97,203,0.25)" : (isDark ? "rgba(255,255,255,0.09)" : "rgba(0,0,0,0.10)");
            string text = isDark || isPrivate ? "#ffffff" : "#241f31";
            string muted = isDark || isPrivate ? "#9a9996" : "#5e5c64";
            string accent = isPrivate ? "#c061cb" : "#3584e4";
            string badgeTitle = isPrivate ? "Modo Privado Furtivo Ativo" : "GNOME Adwaita • EcoGuard 200MB";
            string subtitle = isPrivate
                ? "Zero histórico, zero cookies salvos no disco. Pressione Alt+Q a qualquer momento para o Modo Pânico."
                : "Navegação rápida com bloqueador nativo em nível de rede e controle inteligente de memória.";

            string html = @"<!DOCTYPE html>
<html lang='pt-BR'>
<head>
<meta charset='UTF-8'>
<title>Nova Aba</title>
<style>
  :root {
    --bg: " + bg + @";
    --card: " + card + @";
    --card-hover: " + cardHover + @";
    --border: " + border + @";
    --text: " + text + @";
    --muted: " + muted + @";
    --accent: " + accent + @";
  }
  * { box-sizing: border-box; margin: 0; padding: 0; }
  body {
    background: var(--bg);
    color: var(--text);
    font-family: 'Segoe UI Variable Display', 'Segoe UI', system-ui, -apple-system, sans-serif;
    min-height: 100vh;
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    padding: 32px 20px;
    user-select: none;
  }
  .wrap { width: 100%; max-width: 760px; text-align: center; }
  .pill-tag {
    display: inline-flex;
    align-items: center;
    gap: 8px;
    padding: 6px 14px;
    border-radius: 999px;
    background: var(--card);
    border: 1px solid var(--border);
    font-size: 12px;
    font-weight: 600;
    color: var(--accent);
    margin-bottom: 18px;
  }
  h1 {
    font-size: 36px;
    font-weight: 700;
    letter-spacing: -0.8px;
    margin-bottom: 8px;
  }
  .sub {
    color: var(--muted);
    font-size: 14px;
    max-width: 560px;
    margin: 0 auto 28px;
    line-height: 1.5;
  }
  .search-box {
    display: flex;
    align-items: center;
    background: var(--card);
    border: 1.5px solid var(--border);
    border-radius: 999px;
    padding: 6px 8px 6px 20px;
    max-width: 620px;
    margin: 0 auto 14px;
    box-shadow: 0 8px 24px rgba(0,0,0,0.14);
    transition: border-color 0.15s, box-shadow 0.15s;
  }
  .search-box:focus-within {
    border-color: var(--accent);
    box-shadow: 0 0 0 3px rgba(53,132,228,0.22);
  }
  .search-box input {
    flex: 1;
    border: none;
    outline: none;
    background: transparent;
    color: var(--text);
    font-size: 15px;
    padding: 8px 0;
  }
  .search-btn {
    background: var(--accent);
    color: #fff;
    border: none;
    border-radius: 999px;
    padding: 10px 22px;
    font-weight: 600;
    font-size: 13px;
    cursor: pointer;
    transition: opacity 0.15s;
  }
  .search-btn:hover { opacity: 0.9; }
  .engines {
    display: flex;
    justify-content: center;
    gap: 8px;
    margin-bottom: 32px;
    flex-wrap: wrap;
  }
  .eng-btn {
    background: var(--card);
    border: 1px solid var(--border);
    color: var(--muted);
    padding: 5px 13px;
    border-radius: 999px;
    font-size: 12px;
    cursor: pointer;
    transition: all 0.15s;
  }
  .eng-btn.active, .eng-btn:hover {
    color: #fff;
    background: var(--accent);
    border-color: var(--accent);
  }
  .grid {
    display: grid;
    grid-template-columns: repeat(4, 1fr);
    gap: 12px;
    margin-bottom: 28px;
  }
  @media (max-width: 620px) { .grid { grid-template-columns: repeat(2, 1fr); } }
  .tile {
    background: var(--card);
    border: 1px solid var(--border);
    border-radius: 14px;
    padding: 16px 12px;
    text-decoration: none;
    color: var(--text);
    display: flex;
    flex-direction: column;
    align-items: center;
    gap: 10px;
    transition: transform 0.14s, background 0.14s, border-color 0.14s;
  }
  .tile:hover {
    background: var(--card-hover);
    transform: translateY(-2px);
    border-color: var(--accent);
  }
  .tile-icon {
    width: 42px;
    height: 42px;
    border-radius: 11px;
    display: flex;
    align-items: center;
    justify-content: center;
    font-weight: 700;
    font-size: 17px;
    color: #fff;
  }
  .tile span { font-size: 13px; font-weight: 500; }
  .stats {
    display: grid;
    grid-template-columns: repeat(3, 1fr);
    gap: 12px;
  }
  .stat-card {
    background: var(--card);
    border: 1px solid var(--border);
    border-radius: 12px;
    padding: 14px;
  }
  .stat-val { font-size: 20px; font-weight: 700; color: var(--accent); margin-bottom: 3px; }
  .stat-lbl { font-size: 11px; color: var(--muted); text-transform: uppercase; letter-spacing: 0.5px; }
</style>
</head>
<body>
  <div class='wrap'>
    <div class='pill-tag'>⚡ " + badgeTitle + @"</div>
    <h1>BroserLite</h1>
    <p class='sub'>" + subtitle + @"</p>

    <form class='search-box' onsubmit='doSearch(event)'>
      <input id='q' type='text' placeholder='Pesquisar na web ou digitar URL...' autofocus autocomplete='off'>
      <button class='search-btn' type='submit'>Pesquisar</button>
    </form>

    <div class='engines'>
      <button type='button' class='eng-btn active' data-eng='ddg' onclick='setEng(this)'>DuckDuckGo</button>
      <button type='button' class='eng-btn' data-eng='google' onclick='setEng(this)'>Google</button>
      <button type='button' class='eng-btn' data-eng='brave' onclick='setEng(this)'>Brave Search</button>
      <button type='button' class='eng-btn' data-eng='yt' onclick='setEng(this)'>YouTube</button>
    </div>

    <div class='grid'>
      <a class='tile' href='https://www.youtube.com'>
        <div class='tile-icon' style='background:#e01b24'>▶</div>
        <span>YouTube</span>
      </a>
      <a class='tile' href='https://www.google.com'>
        <div class='tile-icon' style='background:#3584e4'>G</div>
        <span>Google</span>
      </a>
      <a class='tile' href='https://www.reddit.com'>
        <div class='tile-icon' style='background:#ff7800'>r/</div>
        <span>Reddit</span>
      </a>
      <a class='tile' href='https://github.com'>
        <div class='tile-icon' style='background:#3d3846'>&lt;/&gt;</div>
        <span>GitHub</span>
      </a>
      <a class='tile' href='https://web.whatsapp.com'>
        <div class='tile-icon' style='background:#2ec27e'>W</div>
        <span>WhatsApp</span>
      </a>
      <a class='tile' href='https://pt.wikipedia.org'>
        <div class='tile-icon' style='background:#5e5c64'>W</div>
        <span>Wikipédia</span>
      </a>
      <a class='tile' href='https://www.twitch.tv'>
        <div class='tile-icon' style='background:#9141ac'>Tw</div>
        <span>Twitch</span>
      </a>
      <a class='tile' href='https://duckduckgo.com'>
        <div class='tile-icon' style='background:#e66100'>D</div>
        <span>Busca Privada</span>
      </a>
    </div>

    <div class='stats'>
      <div class='stat-card'>
        <div class='stat-val' style='color:#2ec27e'>" + blockedAds + @"</div>
        <div class='stat-lbl'>Anúncios / Trackers Bloqueados</div>
      </div>
      <div class='stat-card'>
        <div class='stat-val'>" + currentRamMb + @" MB</div>
        <div class='stat-lbl'>Consumo Atual de RAM</div>
      </div>
      <div class='stat-card'>
        <div class='stat-val'>" + activeExts + @" ativas</div>
        <div class='stat-lbl'>Extensões &amp; Userscripts</div>
      </div>
    </div>
  </div>

  <script>
    var currentEng = localStorage.getItem('broser_eng') || 'ddg';
    function updatePills() {
      var btns = document.querySelectorAll('.eng-btn');
      for (var i = 0; i < btns.length; i++) {
        btns[i].classList.toggle('active', btns[i].getAttribute('data-eng') === currentEng);
      }
    }
    updatePills();
    function setEng(btn) {
      currentEng = btn.getAttribute('data-eng');
      localStorage.setItem('broser_eng', currentEng);
      updatePills();
      document.getElementById('q').focus();
    }
    function doSearch(e) {
      e.preventDefault();
      var v = document.getElementById('q').value.trim();
      if (!v) return;
      if (v.indexOf('http://') === 0 || v.indexOf('https://') === 0) {
        location.href = v; return;
      }
      if (v.indexOf('.') !== -1 && v.indexOf(' ') === -1) {
        location.href = 'https://' + v; return;
      }
      var enc = encodeURIComponent(v);
      if (currentEng === 'google') location.href = 'https://www.google.com/search?q=' + enc;
      else if (currentEng === 'brave') location.href = 'https://search.brave.com/search?q=' + enc;
      else if (currentEng === 'yt') location.href = 'https://www.youtube.com/results?search_query=' + enc;
      else location.href = 'https://duckduckgo.com/?q=' + enc;
    }
  </script>
</body>
</html>";
            return html;
        }

        public static string BuildPanicStudyHtml()
        {
            return @"<!DOCTYPE html>
<html lang='pt-BR'>
<head>
<meta charset='UTF-8'>
<title>Cálculo Diferencial e Integral I — Material de Estudo</title>
<style>
  body { font-family: Georgia, 'Times New Roman', serif; background: #ffffff; color: #202122; margin: 0; padding: 36px 60px; line-height: 1.7; }
  .box { max-width: 820px; margin: 0 auto; }
  h1 { font-size: 28px; border-bottom: 1px solid #a2a9b1; padding-bottom: 8px; font-weight: normal; }
  h2 { font-size: 20px; border-bottom: 1px solid #eaecf0; padding-bottom: 4px; margin-top: 28px; font-weight: normal; }
  .formula { background: #f8f9fa; border: 1px solid #eaecf0; padding: 14px 20px; font-family: 'Cambria Math', Consolas, monospace; margin: 16px 0; font-size: 16px; }
  .note { color: #54595d; font-size: 13px; margin-top: 32px; border-top: 1px solid #eaecf0; padding-top: 12px; font-family: sans-serif; }
</style>
</head>
<body>
  <div class='box'>
    <h1>Teorema Fundamental do Cálculo e Limites</h1>
    <p>Em análise matemática, o <b>Teorema Fundamental do Cálculo</b> conecta os conceitos de diferenciação e integração de funções contínuas em um intervalo fechado <i>[a, b]</i>, demonstrando que essas duas operações são essencialmente inversas.</p>
    <div class='formula'>f'(x) = lim (h → 0) [ f(x + h) - f(x) ] / h</div>
    <h2>1. Primeira Parte do Teorema</h2>
    <p>Seja <i>f</i> uma função real integrável definida em um intervalo fechado <i>[a, b]</i>. Se definirmos <i>F</i> em <i>[a, b]</i> por:</p>
    <div class='formula'>F(x) = ∫[a, x] f(t) dt</div>
    <p>então <i>F</i> é uniformemente contínua em <i>[a, b]</i>. Além disso, em todo ponto <i>x</i> onde <i>f</i> é contínua, <i>F</i> é diferenciável e <i>F'(x) = f(x)</i>.</p>
    <h2>2. Exercícios de Revisão</h2>
    <ul>
      <li>Calcule a derivada de <i>g(x) = 3x⁴ - 7x² + 12x - 5</i> aplicando a regra da potência.</li>
      <li>Determine a integral definida de <i>sen(x) · cos(x) dx</i> no intervalo <i>[0, π/2]</i>.</li>
      <li>Verifique a continuidade lateral nos pontos críticos de inflexão.</li>
    </ul>
    <div class='note'>Resumo acadêmico — Pressione <b>Alt + Q</b> para retornar à sessão anterior.</div>
  </div>
</body>
</html>";
        }
    }
}
