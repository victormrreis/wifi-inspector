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

# Wi-Fi Inspector 2.0

**O Wi-Fi está conectado, mas nenhum site abre. Por onde começar?** No Windows, abra **Testes → Iniciar teste** e compare as respostas do roteador, do servidor DNS e de um destino na internet. O Wi-Fi Inspector mostra a latência, a variação entre as respostas (*jitter*) e a perda de pacotes em cada etapa.

[Baixar para Windows x64](https://github.com/victormrreis/wifi-inspector/releases/latest) · [Ver as telas](#capturas-de-tela) · [Examinar o código](#arquitetura) · [English](#english-summary)

## Como interpretar um teste

| O que você observa | Próxima verificação |
| --- | --- |
| Há perda de pacotes já no roteador. | Aproxime-se do ponto de acesso, veja o histórico do sinal e repita o teste. |
| O roteador responde bem, mas o destino externo demora. | Compare com outro destino antes de atribuir a lentidão ao Wi-Fi ou ao provedor. |
| Só o servidor DNS fica sem resposta. | Confira se os sites abrem. O teste envia pings ao endereço do servidor. Ele não testa a resolução de nomes, e alguns servidores bloqueiam ping. |

Para explorar o aplicativo sem uma placa Wi-Fi, ative **Configurações → Modo demonstração (dados fictícios)**. O radar mostra 18 redes simuladas. Nesse modo, os testes de conexão, a velocidade e o IP público também são simulados.

## Download e Instalação

### Instalação em 3 passos

1. Abra a página de [Releases](https://github.com/victormrreis/wifi-inspector/releases/latest). Para a versão 2.0.0.0 x64, baixe `WiFiInspector_2.0.0.0_x64.msix`, `WiFiInspector.cer`, `Instalar.ps1` e `SHA256SUMS.txt` na mesma pasta.
2. Confira a origem dos arquivos e os hashes publicados. A instalação adiciona o certificado ao repositório **Pessoas Confiáveis** do computador e requer permissão de administrador. Prossiga apenas se confiar no certificado.
3. Escolha **um** dos métodos abaixo. Depois, abra **Wi-Fi Inspector** pelo menu Iniciar.

**Pelo PowerShell** — Revise [`Instalar.ps1`](installer/Instalar.ps1). Clique com o botão direito no arquivo e escolha **Executar com o PowerShell**. O script importa o certificado e instala o MSIX. Se encontrar uma versão de desenvolvimento, pede confirmação antes de removê-la para todos os usuários.

**Manualmente** — Abra `WiFiInspector.cer` e selecione **Instalar Certificado → Máquina Local → Colocar todos os certificados no repositório a seguir → Pessoas Confiáveis** (*Trusted People*). Em seguida, abra o arquivo `.msix` e escolha **Instalar**.

---

## Capturas de Tela

<p align="center">
  <img src="docs/images/radar.gif" alt="Radar animado em tempo real" width="460" />
  <br />
  <em>Quanto mais forte o sinal, mais perto do centro. O ângulo não indica a direção física do roteador.</em>
</p>

| Visão geral (Tema Escuro / Claro automático) | Lista de redes e inspeção de IEs 802.11 |
| :---: | :---: |
| <picture><source media="(prefers-color-scheme: light)" srcset="docs/images/dashboard-light.png" /><source media="(prefers-color-scheme: dark)" srcset="docs/images/dashboard.png" /><img src="docs/images/dashboard.png" alt="Visão geral" /></picture><br /><sub>Painel de conexão atual, radar animado, minigráfico de 2 min e resumo por banda</sub> | <picture><source media="(prefers-color-scheme: light)" srcset="docs/images/networks-light.png" /><source media="(prefers-color-scheme: dark)" srcset="docs/images/networks.png" /><img src="docs/images/networks.png" alt="Redes detectadas" /></picture><br /><sub>Tabela filtrável por banda/SSID com detalhes completos do BSS e exportação CSV</sub> |
| **Ocupação de canais (2,4 GHz)** | **Ocupação de canais (5 GHz)** |
| ![Canais 2,4 GHz](docs/images/channels-24.png)<br /><sub>Espectro 2,4 GHz com recomendação automática entre os canais 1, 6 e 11</sub> | ![Canais 5 GHz](docs/images/channels-5.png)<br /><sub>Espectro 5 GHz exibindo curvas de 40/80/160 MHz e alerta de canais DFS</sub> |
| **Histórico de sinal (RSSI)** | **Localizar ponto de acesso** |
| ![Histórico de sinal](docs/images/history.png)<br /><sub>Gráfico temporal multissérie com faixas de qualidade e janela configurável (1 a 30 min)</sub> | ![Localizar AP](docs/images/locate.png)<br /><sub>Medidor de proximidade com atualização de 1 s e cadência sonora estilo Geiger</sub> |
| **Testes e diagnóstico de rede** | **Configurações e modo demonstração** |
| ![Testes de conexão](docs/images/tests.png)<br /><sub>Ping em sequência para roteador, servidor DNS e destino externo. Teste de download opcional pela Cloudflare.</sub> | ![Configurações](docs/images/settings.png)<br /><sub>Seleção de adaptador, intervalo, unidade (dBm/%), tema Mica e modo demonstração</sub> |

---

## Recursos

- **Radar e histórico** — compare a intensidade do sinal (RSSI) em dBm ou porcentagem. Acompanhe vários pontos de acesso no mesmo gráfico para observar oscilações ao longo do tempo.
- **Localizar AP** — selecione um ponto de acesso e acompanhe o medidor e os sinais sonoros enquanto se desloca. A intensidade varia com a distância, as paredes e outros obstáculos.
- **Canais** — visualize redes de 2,4, 5 e 6 GHz com larguras de 20, 40, 80 ou 160 MHz. O [consultor de canais](src/WiFiInspector/Services/ChannelAdvisor.cs) estima a sobreposição entre redes e sugere um dos canais 1, 6 e 11 em 2,4 GHz ou um canal sem DFS em 5 GHz.
- **Detalhes da rede** — o aplicativo interpreta os elementos 802.11 anunciados pelos pontos de acesso. Identifica Wi-Fi 4 a 7, inclusive 6E, e modos de segurança como WPA2, WPA3 e OWE. Quando a rede anuncia *BSS Load*, mostra também quantos clientes estão associados e a ocupação do canal.
- **Testes** — consulte os dados do adaptador, compare tempos de resposta e execute, se quiser, a medição de download ou a consulta do IP público.
- **Perfis e exportação** — conecte-se à rede escolhida, crie perfis WLAN ou exporte a lista de pontos de acesso em CSV (UTF-8, delimitador `;`).

Os dados disponíveis dependem do adaptador, do driver e das informações que cada ponto de acesso anuncia.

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
| **Diagnóstico de Rede** | Ping básico e link externo para `speedtest.net` + `whatismyip.org` (extinto) | **Latência, perda e jitter** com diagnóstico automático + **download Cloudflare** + **IP via `api.ipify.org`** |

> **Nota histórica e isenção de afiliação:** Este projeto foi inspirado historicamente no utilitário *Xirrus Wi-Fi Inspector 1.1.1* (2010), analisado para estudo de interoperabilidade no Windows moderno. O **Wi-Fi Inspector 2.0** é um software livre reescrito integralmente do zero e **não possui qualquer afiliação, endosso ou vínculo com a Xirrus, Cambium Networks ou DevExpress**. Nenhum código, binário, ícone ou ativo do software original é utilizado neste repositório.

---

## Privacidade

**Redes próximas.** No Windows 11 24H2 ou posterior, a leitura das redes próximas pode exigir permissão de Localização. Se a lista estiver vazia, confira essa permissão e o adaptador selecionado. Os dados de redes são processados localmente. Antes de compartilhar um CSV, revise os nomes e identificadores das redes.

**Testes de conexão.** Ao iniciar o teste, o aplicativo envia pings ao gateway, ao servidor DNS disponível e ao destino configurado. Se o campo de destino estiver vazio, usa `1.1.1.1`.

**Consultas opcionais.** Na tela **Testes**, cada ação abaixo gera uma requisição externa. O serviço de destino recebe o IP da conexão.

| Ação | Serviço consultado |
| --- | --- |
| Medir a velocidade de download | `https://speed.cloudflare.com/__down?bytes=25000000` entrega 25 MB que o aplicativo descarta após a medição. |
| Consultar o IP público | `https://api.ipify.org` retorna o endereço IP público. |

O [código de diagnóstico](src/WiFiInspector/Services/NetworkDiagnostics.cs) mostra quais dados são simulados no modo demonstração.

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
| [`src/WiFiInspector/Services/WlanClient.cs`](src/WiFiInspector/Services/WlanClient.cs) | Integração com a Native Wifi API para leitura dos blocos `WLAN_BSS_ENTRY` de 360 bytes, associação atual e geração de perfis XML WLAN (incluindo WPA3-SAE). |
| [`src/WiFiInspector/Services/IeParser.cs`](src/WiFiInspector/Services/IeParser.cs) | Decodificador manual de *Information Elements* 802.11: País (ID 7), BSS Load (ID 11), HT (45/61), RSN/WPA3 (48), VHT (191/192), WPA1 Vendor (221) e extensões HE/EHT 6 GHz (255). |
| [`src/WiFiInspector/Services/WifiMonitor.cs`](src/WiFiInspector/Services/WifiMonitor.cs) | Serviço central (`ObservableObject`) com varredura periódica, retenção de histórico de sinal (até 600 amostras por BSSID) e chaveamento transparente para o modo demonstração. |
| [`src/WiFiInspector/Services/ChannelAdvisor.cs`](src/WiFiInspector/Services/ChannelAdvisor.cs) | Algoritmo de recomendação de canal em 2,4 GHz (1, 6, 11) e 5 GHz (canais sem DFS) que atribui mais peso às redes sobrepostas com sinal forte. |
| [`src/WiFiInspector/Services/NetworkDiagnostics.cs`](src/WiFiInspector/Services/NetworkDiagnostics.cs) | Coleta propriedades IP do adaptador, executa bateria de pings com cálculo de *jitter* e perda, mede throughput de download via Cloudflare e consulta IP público via `ipify`. |
| [`src/WiFiInspector/Services/DemoData.cs`](src/WiFiInspector/Services/DemoData.cs) | Gerador determinístico/senoidal de 18 redes fictícias (2,4 / 5 / 6 GHz, OUI local `02:00:00:...`) e conexão simulada para testes sem adaptador Wi-Fi e capturas de tela. |
| [`src/WiFiInspector/Services/Tone.cs`](src/WiFiInspector/Services/Tone.cs) | Sintetizador de áudio PCM *in-memory* (onda senoidal com envelope de ataque/queda de 8 ms) reproduzido via `SoundPlayer` no modo Localizar AP. |
| [`src/WiFiInspector/Controls/`](src/WiFiInspector/Controls/RadarControl.cs) | Controles vetoriais customizados sobre `Canvas` com suporte a temas: `RadarControl`, `ChannelGraph`, `SignalChart` e `SignalGauge`. |
| [`src/WiFiInspector/Pages/`](src/WiFiInspector/Pages/DashboardPage.xaml) | As 7 páginas de navegação WinUI 3: `DashboardPage`, `NetworksPage`, `HistoryPage`, `ChannelsPage`, `LocatePage`, `TestsPage` e `SettingsPage`. |

---

## Roadmap

Os itens abaixo são planos para versões futuras.

- [ ] **Pacote nativo ARM64** no Release (Surface / Snapdragon X Elite)
- [ ] **Banco de dados OUI embarcado** para resolução offline do nome do fabricante a partir do BSSID
- [ ] **Exportação de relatórios em HTML e KML** (mapeamento de cobertura)
- [ ] **Assinatura oficial com Azure Trusted Signing** para instalação direta sem importação manual de certificado
- [ ] **Publicação na Microsoft Store**
- [ ] **Localização completa da interface para inglês (`en-US`)**

---

## Contribuição e Licença

Para contribuir, consulte [`CONTRIBUTING.md`](CONTRIBUTING.md) para detalhes sobre compilação, estilo de código e envio de Pull Requests. Para relatar vulnerabilidades, consulte [`SECURITY.md`](SECURITY.md).

Distribuído sob a licença **MIT**. Veja [`LICENSE`](LICENSE) para mais informações.

---

## English Summary

**Wi-Fi says connected, but websites won't load.** Wi-Fi Inspector compares ping results for your router, DNS server and an external host. Use latency, jitter and packet loss to decide what to check next. A ping to a DNS server checks reachability only. It does not perform a DNS lookup.

[Download the Windows x64 release](https://github.com/victormrreis/wifi-inspector/releases/latest) · [Screenshots](#capturas-de-tela) · [Source code](src/WiFiInspector)

### Key Features

- Track signal strength over time, compare nearby networks and use audio cues to locate an access point. The radar shows relative strength, not physical direction.
- Inspect 2.4, 5 and 6 GHz channels, Wi-Fi 4 through 7, channel widths up to 160 MHz, WPA3, OWE and BSS load where advertised.
- Export results to CSV or run a separate 25 MB Cloudflare download test. Public IP lookup uses ipify on request.
- Explore 18 simulated networks without a Wi-Fi adapter. Enable **Modo demonstração** in **Configurações** for simulated test results.

Built with C# 12, .NET 8 and WinUI 3 on the Windows Native Wifi API. The x64 installer adds a certificate to the machine's Trusted People store. Verify the release and certificate before installing.

> **Disclaimer:** Historically inspired by the 2010 *Xirrus Wi-Fi Inspector 1.1.1* utility. This is an independent, clean-room open-source rewrite with **no affiliation with Xirrus, Cambium Networks, or DevExpress**. Licensed under the [MIT License](LICENSE).
