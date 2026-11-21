# Contribuindo com o Wi-Fi Inspector

Obrigado pelo interesse em contribuir com o **Wi-Fi Inspector 2.0**! Este documento reúne as informações necessárias para configurar o ambiente, manter o estilo de código e enviar Pull Requests.

## Como Compilar e Executar

### Pré-requisitos
1. **Windows 10** (2004 / build 19041+) ou **Windows 11** (x64 ou ARM64).
2. [**.NET 8 SDK**](https://dotnet.microsoft.com/download/dotnet/8.0) (o projeto usa C# 12).
3. [**WinApp CLI (`winapp`)**](https://github.com/microsoft/WindowsAppSDK) 0.7 ou superior.
4. **Modo de Desenvolvedor** ativo nas Configurações do Windows (`Configurações > Sistema > Para desenvolvedores`).

### Compilação via linha de comando
Na raiz do repositório:

```powershell
dotnet build src/WiFiInspector/WiFiInspector.csproj -c Release -p:Platform=x64
```

> **Nota sobre caminhos longos:** O arquivo `src/WiFiInspector/Directory.Build.props` redireciona `obj/` e `bin/` para `%LOCALAPPDATA%\WiFiInspectorBuild\` para evitar a limitação de 260 caracteres (`MAX_PATH`) do compilador XAML. Mantenha essa configuração.

### Execução em modo de desenvolvimento
Como o `winapp` é um aplicativo MSIX, gravações dentro de `AppData` são redirecionadas pelo sistema. Sempre utilize um diretório fora de `AppData` em `--output-appx-directory`:

```powershell
winapp run .\src\WiFiInspector --detach --json --output-appx-directory "$env:USERPROFILE\.winapp-layout\wifiinspector-debug-x64"
```

## Estilo de Código e Diretrizes

- **Simplicidade e legibilidade:** prefira código C# direto, enxuto e sem abstrações desnecessárias.
- **Compatibilidade com .NET 8 (C# 12):** utilize `[ObservableProperty]` do `CommunityToolkit.Mvvm` sobre campos privados (ex.: `[ObservableProperty] private string _ssid = "";`). Não converta para propriedades `partial` sem que o projeto migre para o SDK do .NET 9+ (o aviso `WUI3001` está suprimido intencionalmente no `.csproj`).
- **Formatação:** respeite as regras definidas no [`.editorconfig`](.editorconfig) (UTF-8, indentação de 4 espaços para `.cs` e 2 espaços para `.xaml`/`.csproj`).
- **Idioma:** toda a interface do usuário e documentação principal devem estar em **português do Brasil (pt-BR)**; identificadores de código e mensagens de commit seguem o inglês.
- **Segurança e privacidade:**
  - Nunca inclua chaves privadas (`*.pfx`), pacotes binários grandes (`*.msix`) ou diretórios de assinatura (`signing/`) em commits.
  - Ao anexar capturas de tela em Issues ou PRs, utilize o **Modo demonstração** (`Configurações > Exibição > Modo demonstração`) para não expor SSIDs, BSSIDs ou IPs reais.

## Como Abrir um Pull Request

1. Faça um *fork* do repositório e crie uma branch descritiva a partir de `main` (ex.: `feat/oui-lookup` ou `fix/channel-graph-6ghz`).
2. Verifique se o build Release x64 passa sem avisos nem erros (`dotnet build src/WiFiInspector/WiFiInspector.csproj -c Release -p:Platform=x64`).
3. Utilize mensagens de commit no padrão **Conventional Commits** em inglês (`feat: ...`, `fix: ...`, `docs: ...`, `chore: ...`).
4. Abra o Pull Request descrevendo claramente o problema resolvido ou a funcionalidade adicionada e, se houver mudanças visuais, inclua capturas feitas em modo demonstração.
