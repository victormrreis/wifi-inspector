# Changelog

Todas as mudanças notáveis neste projeto serão documentadas neste arquivo.

O formato é baseado em [Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/),
e este projeto adere ao [Versionamento Semântico](https://semver.org/lang/pt-BR/).

## [2.0.0] - 2026-11-21

### Adicionado
- **Aplicativo WinUI 3 nativo para Windows 11** em .NET 8 (C# 12) e Windows App SDK 1.8, com suporte a Mica e temas Claro, Escuro e Sistema.
- **Integração direta com a Native Wifi API (`wlanapi.dll`)** via P/Invoke (`WlanNative.cs`, `WlanClient.cs`), substituindo drivers legados NDIS/WRAPI.
- **Decodificador manual de Information Elements 802.11 (`IeParser.cs`)**:
  - Suporte a **Wi-Fi 4 (802.11n)**, **Wi-Fi 5 (802.11ac)**, **Wi-Fi 6 / 6E (802.11ax)** e **Wi-Fi 7 (802.11be)**.
  - Suporte às bandas de **2,4 GHz, 5 GHz e 6 GHz** e larguras de canal de **20, 40, 80 e 160 MHz**.
  - Detecção de **WPA3-Personal (SAE)**, **WPA2/WPA3 misto**, **WPA3-Enterprise 192-bit**, **Enhanced Open (OWE)** e cifras **AES-CCMP / GCMP-256**.
  - Leitura de **BSS Load** (clientes conectados ao AP e utilização do canal) e código de país (802.11d).
- **Página Visão geral (`DashboardPage`)**: card da conexão atual, detalhes de IP/MAC/gateway/DNS, **Radar animado** (`RadarControl`), minigráfico de sinal de 2 minutos e blocos de resumo por banda.
- **Página Redes (`NetworksPage`)**: tabela ordenável com busca instantânea, filtro por banda, agrupamento por SSID ("Um por SSID"), painel lateral de detalhes, conexão direta com criação de perfil WLAN e exportação para **CSV**.
- **Página Histórico de sinal (`HistoryPage`)**: gráfico temporal multissérie (`SignalChart`) com janelas de 1, 5, 10 e 30 minutos e faixas visuais de qualidade.
- **Página Canais (`ChannelsPage`)**: gráfico de ocupação espectral (`ChannelGraph`) para 2,4 GHz, 5 GHz e 6 GHz com recomendação automática de canal (`ChannelAdvisor`).
- **Página Localizar AP (`LocatePage`)**: medidor em arco de 270° (`SignalGauge`) com atualização a cada segundo e bipes sintetizados em PCM (`Tone.cs`) com cadência proporcional ao RSSI.
- **Página Testes (`TestsPage`)**: diagnóstico de conexão com pings para gateway, DNS e internet (média, mínimo, máximo, perda e *jitter*), teste de velocidade de download via Cloudflare e consulta de IP público via `api.ipify.org` sob demanda.
- **Modo demonstração (`DemoData.cs`)**: simulação de 18 redes fictícias com variação senoidal de sinal e respostas de diagnóstico controladas, permitindo testar o app sem adaptador Wi-Fi ou permissão de Localização.
- **Empacotamento MSIX autocontido** com script PowerShell (`installer/Instalar.ps1`) para instalação simplificada.
