# Wi-Fi Inspector — Instruções de Build

## Requisitos

- Windows 10 (2004 / build 19041+) ou Windows 11 (x64 ou ARM64)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (C# 12)
- [WinApp CLI](https://github.com/microsoft/WindowsAppSDK) 0.7+ (para execução e empacotamento MSIX)
- **Modo de Desenvolvedor** ativo no Windows (`Configurações > Sistema > Para desenvolvedores`)

## Compilar (CLI)

A partir da raiz do repositório:

```powershell
dotnet build src/WiFiInspector/WiFiInspector.csproj -c Release -p:Platform=x64
```

## Executar em modo de desenvolvimento

```powershell
winapp run .\src\WiFiInspector --detach --json --output-appx-directory "$env:USERPROFILE\.winapp-layout\wifiinspector-debug-x64"
```

## Notas importantes de ambiente

1. **`Directory.Build.props`**: redireciona `obj/` e `bin/` para `%LOCALAPPDATA%\WiFiInspectorBuild\` para evitar falhas do compilador XAML com caminhos acima de 260 caracteres (`MAX_PATH`).
2. **WinApp CLI (`winapp`)**: por ser distribuído como pacote MSIX, gravações dentro de `AppData` sofrem redirecionamento virtual do sistema. Sempre aponte `--output` e `--output-appx-directory` para fora de `AppData` (ex.: `$env:USERPROFILE\.winapp-layout\...`).
3. **Permissão de Localização**: no Windows 11 24H2+, a API `wlanapi.dll` exige permissão de Localização concedida para retornar a lista de redes Wi-Fi.
