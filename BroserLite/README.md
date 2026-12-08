# ⚡ BroserLite 2.0 — GNOME Edition (Ultra-Light Windows Browser)

Navegador nativo ultra-leve compilado em C# x64 + CoreWebView2 Low-Memory Engine, projetado para consumir **menos de 200 MB de RAM** mesmo rodando sites modernos como **YouTube**, com visual **GNOME 47 Adwaita**, bloqueador de anúncios em nível de rede e instalador standalone de **~295 KB**.

## 📦 Arquivos Principais

- **Instalador Leve (~295 KB):** `D:\BroserLite\dist\BroserLite-Setup.exe`
  - Instala em `%LocalAppData%\Programs\BroserLite` (sem exigir Administrador), cria atalhos na Área de Trabalho e Menu Iniciar, e registra desinstalador no Windows.
- **Executável Portátil (~106 KB):** `D:\BroserLite\bin\BroserLite.exe`
- **Pasta de Extensões & Userscripts:** `D:\BroserLite\extensions\`
  - Suporta extensões nativas (`manifest.json` + `script.js` + `style.css`) e scripts padrão **Tampermonkey / GreasyFork (`*.user.js`)**!

## ⌨️ Atalhos Rápidos

| Atalho | Ação |
|---|---|
| `Alt + Q` | **🚨 Modo Pânico / Estudo Instantâneo** (muta áudio, pausa vídeos, esconde abas e abre resumo acadêmico de Cálculo I; pressione `Alt + Q` novamente para restaurar) |
| `Ctrl + Shift + N` | **🕶 Nova Aba Privada Furtiva** (`IsInPrivateModeEnabled` — zero histórico ou cookies salvos no disco) |
| `Ctrl + T` | Nova Aba |
| `Ctrl + W` | Fechar Aba Atual (ou clique com o botão do meio na aba) |
| `Ctrl + L` | Focar Barra de Endereço / Pesquisa |
| `F5` / `Ctrl + R` | Recarregar Página |
| `F11` | Tela Cheia |

## 🛠 Recompilar do Código-Fonte

```powershell
powershell -ExecutionPolicy Bypass -File D:\BroserLite\build.ps1
```
