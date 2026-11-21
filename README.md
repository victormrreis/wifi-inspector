<p align="center">
  <img src="docs/images/banner.png" alt="Wi-Fi Inspector 2.0 — Inspetor de redes Wi-Fi para Windows 11" width="100%" />
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Windows%2011-0078D4?logo=windows11&logoColor=white" alt="Windows 11" />
  <img src="https://img.shields.io/badge/.NET%208-512BD4?logo=dotnet&logoColor=white" alt=".NET 8" />
  <img src="https://img.shields.io/badge/WinUI%203-Windows%20App%20SDK%201.8-00A4EF?logo=windows&logoColor=white" alt="WinUI 3" />
  <a href="LICENSE"><img src="https://img.shields.io/badge/Licen%C3%A7a-MIT-green.svg" alt="Licença MIT" /></a>
  <a href="https://github.com/victormrreis/wifi-inspector/releases/latest"><img src="https://img.shields.io/github/v/release/victormrreis/wifi-inspector?label=Release&color=00B4D8" alt="Último Release" /></a>
  <a href="https://github.com/victormrreis/wifi-inspector/actions/workflows/build.yml"><img src="https://github.com/victormrreis/wifi-inspector/actions/workflows/build.yml/badge.svg" alt="Status do Build" /></a>
</p>

O **Wi-Fi Inspector 2.0** é um inspetor e analisador de redes sem fio nativo para Windows 11, construído do zero com **WinUI 3**, **.NET 8** e **Mica** sobre a **Native Wifi API (`wlanapi.dll`)**. Ele decodifica diretamente os *Information Elements* 802.11 dos quadros de beacon para exibir radar em tempo real, ocupação de espectro em 2,4 / 5 / 6 GHz, Wi-Fi 6/6E/7, larguras de canal de até 160 MHz, WPA3 e carga do ponto de acesso (BSS Load). Leve, autocontido e sem drivers legados, traz ferramentas completas de localização física de APs e diagnóstico de conectividade.

---

## Download e Instalação

Baixe a versão mais recente na página de [**Releases**](https://github.com/victormrreis/wifi-inspector/releases/latest) (`WiFiInspector_2.0.0.0_x64.msix`, `WiFiInspector.cer` e `Instalar.ps1`).

### Instalação em 3 passos

1. **Baixe os arquivos do Release** (`WiFiInspector_2.0.0.0_x64.msix`, `WiFiInspector.cer` e `Instalar.ps1`) na mesma pasta.
2. **Opção automática (recomendada):** clique com o botão direito em [`Instalar.ps1`](installer/Instalar.ps1) → **"Executar com o PowerShell"** e confirme a elevação de administrador. O script importa o certificado e instala o pacote MSIX automaticamente.
3. **Opção manual:** dê dois cliques em `WiFiInspector.cer` → *Instalar Certificado* → *Máquina Local* → *Colocar todos os certificados no repositório a seguir* → **Pessoas Confiáveis** (*Trusted People*) e, em seguida, abra o arquivo `WiFiInspector_2.0.0.0_x64.msix` e clique em **Instalar**.

---

## Capturas de Tela

<p align="center">
  <img src="docs/images/radar.gif" alt="Radar animado em tempo real" width="460" />
  <br />
  <em>Radar em tempo real: distância até o centro proporcional ao nível de sinal (dBm)</em>
</p>

| Visão geral (Tema Escuro / Claro automático) | Lista de redes e inspeção de IEs 802.11 |
| :---: | :---: |
| <picture><source media="(prefers-color-scheme: light)" srcset="docs/images/dashboard-light.png" /><source media="(prefers-color-scheme: dark)" srcset="docs/images/dashboard.png" /><img src="docs/images/dashboard.png" alt="Visão geral" /></picture><br /><sub>Painel de conexão atual, radar animado, minigráfico de 2 min e resumo por banda</sub> | <picture><source media="(prefers-color-scheme: light)" srcset="docs/images/networks-light.png" /><source media="(prefers-color-scheme: dark)" srcset="docs/images/networks.png" /><img src="docs/images/networks.png" alt="Redes detectadas" /></picture><br /><sub>Tabela filtrável por banda/SSID com detalhes completos do BSS e exportação CSV</sub> |
| **Ocupação de canais (2,4 GHz)** | **Ocupação de canais (5 GHz)** |
| ![Canais 2,4 GHz](docs/images/channels-24.png)<br /><sub>Espectro 2,4 GHz com recomendação automática entre os canais 1, 6 e 11</sub> | ![Canais 5 GHz](docs/images/channels-5.png)<br /><sub>Espectro 5 GHz exibindo curvas de 40/80/160 MHz e alerta de canais DFS</sub> |
| **Histórico de sinal (RSSI)** | **Localizar ponto de acesso** |
| ![Histórico de sinal](docs/images/history.png)<br /><sub>Gráfico temporal multissérie com faixas de qualidade e janela configurável (1 a 30 min)</sub> | ![Localizar AP](docs/images/locate.png)<br /><sub>Medidor de proximidade com atualização de 1 s e cadência sonora estilo Geiger</sub> |
| **Testes e diagnóstico de rede** | **Configurações e modo demonstração** |
| ![Testes de conexão](docs/images/tests.png)<br /><sub>Ping simultâneo para gateway, DNS e internet (latência, perda e jitter) + velocidade Cloudflare</sub> | ![Configurações](docs/images/settings.png)<br /><sub>Seleção de adaptador, intervalo, unidade (dBm/%), tema Mica e modo demonstração</sub> |

---

## Recursos

- 📡 **Radar Wi-Fi animado** — visualização polar em tempo real onde pontos de acesso mais fortes ficam próximos ao centro, com clique rápido para iniciar a localização física do AP.
- 🚀 **Suporte a Wi-Fi 4, 5, 6, 6E e 7 (802.11n/ac/ax/be)** — decodificação direta dos elementos HT, VHT, HE e EHT nos quadros 802.11.
- 📶 **Bandas de 2,4 GHz, 5 GHz e 6 GHz** — identificação completa de canais e frequências, incluindo o espectro de 6 GHz (5955–7115 MHz) e larguras de **20, 40, 80 e 160 MHz**.
- 🔐 **Segurança moderna (WPA3 e OWE)** — leitura detalhada do elemento RSN (AKM suites e cifras pairwise) para distinguir WPA2-Personal/Enterprise, WPA3-Personal (SAE), modo misto WPA2/WPA3, WPA3-Enterprise 192-bit, *Enhanced Open* (OWE) e cifras AES-CCMP / GCMP-256.
- 👥 **Telemetria BSS Load (802.11k/e)** — exibe a quantidade de clientes conectados ao AP (`Station Count`) e a porcentagem de ocupação do canal reportada pelo próprio roteador.
- 📊 **Analisador e consultor de canais** — gráfico espectral por banda com cálculo ponderado de interferência de canal adjacente e co-canal para recomendar o melhor canal livre.
- 🧭 **Localizador físico de AP (*Locate AP*)** — medidor em arco de 270° atualizado a cada segundo com bipes sintetizados em PCM cuja frequência e cadência aumentam ao se aproximar do transmissor.
- 🩺 **Diagnóstico inteligente de conexão** — testa gateway local, servidor DNS e internet, calculando latência média/mín/máx, perda de pacotes e *jitter*, com veredito em linguagem simples.
- ⚡ **Teste de velocidade e IP público sob demanda** — medição de download via `speed.cloudflare.com` e consulta de IP externo via `api.ipify.org`, acionados exclusivamente quando o usuário clica.
- 📁 **Exportação CSV e conexão rápida** — exporta toda a tabela de BSS para CSV (UTF-8 com separador `;`) e permite conectar ou criar perfis WLAN diretamente pelo aplicativo.
- 🎭 **Modo demonstração integrado** — simula 18 redes nas bandas de 2,4 / 5 / 6 GHz com flutuação senoidal realista de RSSI, funcionando mesmo em máquinas sem placa Wi-Fi.

---

## De 2010 para 2026

| Aspecto | Original (1.1.1 — 2010) | Wi-Fi Inspector 2.0 (2026) |
| :--- | :--- | :--- |
| **Captura WLAN** | Driver `sharpwrapi_Win32` (WRAPI / NDIS 5, incompatível com Windows 10/11) | **Native Wifi API (`wlanapi.dll`)** oficial do Windows + parser próprio de IEs 802.11 |
| **Runtime e Arquitetura** | .NET Framework 2.0 (**x86 32 bits apenas**) + MSVC 8 / MFC 8 | **.NET 8 (C# 12)** nativo **x64 / ARM64**, pacote MSIX autocontido |
| **Interface Gráfica** | Windows Forms + DevExpress 8.3 (Ribbon, XtraGrid, XtraCharts) | **WinUI 3 (Windows App SDK 1.8)** com **Mica**, controles vetoriais próprios e temas Claro/Escuro |
| **Padrões 802.11** | 802.11a/b/g/n (até Wi-Fi 4) | **Wi-Fi 4 / 5 / 6 / 6E / 7** (802.11n/ac/ax/be), banda de **6 GHz** e canais de **20–160 MHz** |
| **Segurança** | Aberta, WEP, WPA, WPA2 | + **WPA3-Personal (SAE)**, **WPA2/WPA3**, **WPA3-Enterprise 192-bit**, **Enhanced Open (OWE)** e **GCMP-256** |
| **Análise de Espectro** | Sem gráfico de ocupação de canais | **Gráfico espectral 2,4 / 5 / 6 GHz** com recomendação automática de canal |
| **Métricas do AP** | Apenas RSSI, canal e modo básico | + **Clientes conectados ao AP**, **uso do canal (BSS Load)**, país (802.11d) e intervalo de beacon |
| **Diagnóstico de Rede** | Ping básico + link externo para `speedtest.net` + `whatismyip.org` (extinto) | **Latência, perda e jitter** com diagnóstico automático + **download Cloudflare** + **IP via `api.ipify.org`** |

> **Nota histórica e isenção de afiliação:** Este projeto foi inspirado historicamente no utilitário *Xirrus Wi-Fi Inspector 1.1.1* (2010), analisado para estudo de interoperabilidade no Windows moderno. O **Wi-Fi Inspector 2.0** é um software livre reescrito integralmente do zero e **não possui qualquer afiliação, endosso ou vínculo com a Xirrus, Cambium Networks ou DevExpress**. Nenhum código, binário, ícone ou ativo do software original é utilizado neste repositório.

---

## Privacidade

- **Por que o Windows pede permissão de Localização?** A partir do Windows 11 24H2, o próprio sistema operacional bloqueia chamadas de `WlanGetNetworkBssList` e `WlanQueryInterface` para aplicativos que não tenham a permissão de Localização ativa (pois SSIDs e BSSIDs próximos poderiam ser usados por terceiros para inferir posição geográfica).
- **Nenhum dado sai do seu computador:** o Wi-Fi Inspector processa todas as informações localmente em memória. Nenhuma lista de redes, SSID, BSSID, endereço MAC ou telemetria é coletada ou enviada para servidores externos.
- **Serviços externos estritamente sob demanda:** o aplicativo só realiza conexões HTTP externas quando você clica explicitamente nos botões da página **Testes**:
  - `https://speed.cloudflare.com/__down?bytes=25000000` — para medir a velocidade de download (baixa 25 MB e descarta os bytes em memória).
  - `https://api.ipify.org` — para consultar o endereço IPv4 público da sua conexão.

---

## Compilar do Código-Fonte

### Requisitos

- **Windows 10** (versão 2004 / build 19041+) ou **Windows 11** (x64 ou ARM64)
- [**.NET 8 SDK**](https://dotnet.microsoft.com/download/dotnet/8.0) (C# 12)
- [**WinApp CLI (`winapp`)**](https://github.com/microsoft/WindowsAppSDK) 0.7+
- **Modo de Desenvolvedor** ativado no Windows (`Configurações > Sistema > Para desenvolvedores`)

### Comandos

```powershell
# 1. Compilar em modo Release (x64)
dotnet build src/WiFiInspector/WiFiInspector.csproj -c Release -p:Platform=x64

# 2. Executar em modo de desenvolvimento via WinApp CLI
winapp run .\src\WiFiInspector --detach --json --output-appx-directory "$env:USERPROFILE\.winapp-layout\wifiinspector-debug-x64"
```

### Particularidades de build que você precisa conhecer

1. **Saída redirecionada (`Directory.Build.props`):** o compilador XAML do WinUI 3 falha quando caminhos intermediários ultrapassam 260 caracteres (`MAX_PATH`). Por isso, [`src/WiFiInspector/Directory.Build.props`](src/WiFiInspector/Directory.Build.props) redireciona `obj/` e `bin/` para `%LOCALAPPDATA%\WiFiInspectorBuild\`.
2. **Redirecionamento de `AppData` no `winapp`:** como o próprio `winapp` roda empacotado como MSIX, gravações feitas por ele dentro de `AppData` são redirecionadas pelo Windows para o contêiner virtual privado do pacote. Sempre passe caminhos **fora de `AppData`** nos parâmetros `--output` e `--output-appx-directory` (por exemplo, `"$env:USERPROFILE\.winapp-layout\..."`).

---

## Arquitetura

```mermaid
flowchart LR
    WLAN["wlanapi.dll<br/>(Native Wifi API)"] --> WN["WlanNative<br/>(P/Invoke Structs)"]
    WN --> WC["WlanClient<br/>(BSS, Perfis, Conexão)"]
    WC --> IEP["IeParser<br/>(RSN, HT/VHT/HE/EHT, BSS Load)"]
    WC --> WM["WifiMonitor<br/>(Estado reativo + Histórico)"]
    IEP --> WM
    DD["DemoData<br/>(18 redes simuladas)"] -. "DemoMode = true" .-> WM
    ND["NetworkDiagnostics<br/>(IP, Ping, Cloudflare, Ipify)"] --> WM
    CA["ChannelAdvisor<br/>(Cálculo de interferência)"] --> WM
    WM --> UI["Pages & Controls<br/>(Dashboard, Radar, Canais, Testes)"]
```

| Arquivo / Pasta | Responsabilidade |
| :--- | :--- |
| [`src/WiFiInspector/Services/WlanNative.cs`](src/WiFiInspector/Services/WlanNative.cs) | Declarações P/Invoke de baixo nível para `wlanapi.dll` (`WlanOpenHandle`, `WlanEnumInterfaces`, `WlanScan`, `WlanGetNetworkBssList`, `WlanQueryInterface`, `WlanConnect`, `WlanSetProfile`). |
| [`src/WiFiInspector/Services/WlanClient.cs`](src/WiFiInspector/Services/WlanClient.cs) | Wrapper gerenciado seguro sobre a Native Wifi API: leitura dos blocos `WLAN_BSS_ENTRY` de 360 bytes, associação atual e geração de perfis XML WLAN (incluindo WPA3-SAE). |
| [`src/WiFiInspector/Services/IeParser.cs`](src/WiFiInspector/Services/IeParser.cs) | Decodificador manual de *Information Elements* 802.11: País (ID 7), BSS Load (ID 11), HT (45/61), RSN/WPA3 (48), VHT (191/192), WPA1 Vendor (221) e extensões HE/EHT 6 GHz (255). |
| [`src/WiFiInspector/Services/WifiMonitor.cs`](src/WiFiInspector/Services/WifiMonitor.cs) | Serviço central (`ObservableObject`) com varredura periódica, retenção de histórico de sinal (até 600 amostras por BSSID) e chaveamento transparente para o modo demonstração. |
| [`src/WiFiInspector/Services/ChannelAdvisor.cs`](src/WiFiInspector/Services/ChannelAdvisor.cs) | Algoritmo de recomendação de canal em 2,4 GHz (1, 6, 11) e 5 GHz (canais sem DFS) ponderado pela potência em mW das redes sobrepostas. |
| [`src/WiFiInspector/Services/NetworkDiagnostics.cs`](src/WiFiInspector/Services/NetworkDiagnostics.cs) | Coleta propriedades IP do adaptador, executa bateria de pings com cálculo de *jitter* e perda, mede throughput de download via Cloudflare e consulta IP público via `ipify`. |
| [`src/WiFiInspector/Services/DemoData.cs`](src/WiFiInspector/Services/DemoData.cs) | Gerador determinístico/senoidal de 18 redes fictícias (2,4 / 5 / 6 GHz, OUI local `02:00:00:...`) e conexão simulada para testes sem adaptador Wi-Fi e capturas de tela. |
| [`src/WiFiInspector/Services/Tone.cs`](src/WiFiInspector/Services/Tone.cs) | Sintetizador de áudio PCM *in-memory* (onda senoidal com envelope de ataque/queda de 8 ms) reproduzido via `SoundPlayer` no modo Localizar AP. |
| [`src/WiFiInspector/Controls/`](src/WiFiInspector/Controls/RadarControl.cs) | Controles vetoriais customizados sobre `Canvas` com suporte a temas: `RadarControl`, `ChannelGraph`, `SignalChart` e `SignalGauge`. |
| [`src/WiFiInspector/Pages/`](src/WiFiInspector/Pages/DashboardPage.xaml) | As 7 páginas de navegação WinUI 3: `DashboardPage`, `NetworksPage`, `HistoryPage`, `ChannelsPage`, `LocatePage`, `TestsPage` e `SettingsPage`. |

---

## Roadmap

- [ ] **Pacote nativo ARM64** no Release (Surface / Snapdragon X Elite)
- [ ] **Banco de dados OUI embarcado** para resolução offline do nome do fabricante a partir do BSSID
- [ ] **Exportação de relatórios em HTML e KML** (mapeamento de cobertura)
- [ ] **Assinatura oficial com Azure Trusted Signing** para instalação direta sem importação manual de certificado
- [ ] **Publicação na Microsoft Store**
- [ ] **Localização completa da interface para inglês (`en-US`)**

---

## Contribuição e Licença

Contribuições são muito bem-vindas! Leia o guia em [`CONTRIBUTING.md`](CONTRIBUTING.md) para detalhes sobre compilação, estilo de código e envio de Pull Requests. Para relatar vulnerabilidades, consulte [`SECURITY.md`](SECURITY.md).

Distribuído sob a licença **MIT**. Veja [`LICENSE`](LICENSE) para mais informações.

---

## English Summary

**Wi-Fi Inspector 2.0** is a modern, native Wi-Fi analyzer and diagnostics tool for **Windows 11** (and Windows 10 2004+), built from scratch with **WinUI 3 (Windows App SDK 1.8)** and **.NET 8 (C# 12)** on top of the Windows **Native Wifi API (`wlanapi.dll`)**.

### Key Features
- **Live Animated Radar & Signal History:** Real-time polar radar view and multi-series RSSI time chart.
- **Full 802.11 IE Decoding (`IeParser.cs`):** Hand-written parser for 802.11 Information Elements supporting **Wi-Fi 4 / 5 / 6 / 6E / 7** (`802.11n/ac/ax/be`), **2.4 / 5 / 6 GHz** bands, **20–160 MHz** channel widths, **WPA3-Personal (SAE)**, **WPA3-Enterprise 192-bit**, **Enhanced Open (OWE)**, and **BSS Load** (station count & channel utilization).
- **Spectrum Channel Graph & Advisor:** Visualizes overlapping channel masks and recommends the least congested channel.
- **AP Locator & Network Diagnostics:** Audio-assisted AP proximity gauge, multi-target ping diagnostics (gateway, DNS, internet latency/loss/jitter), on-demand Cloudflare download speed test, and CSV export.
- **Built-in Demo Mode:** Generates 18 realistic synthetic networks with smooth sinusoidal RSSI variations so the app can be explored even on PCs without a Wi-Fi adapter.

> **Disclaimer:** Historically inspired by the 2010 *Xirrus Wi-Fi Inspector 1.1.1* utility. This is an independent, clean-room open-source rewrite with **no affiliation with Xirrus, Cambium Networks, or DevExpress**. Licensed under the [MIT License](LICENSE).
