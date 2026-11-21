#Requires -Version 7.0
<#
.SYNOPSIS
    Inicia o Wi-Fi Inspector 2.0 em modo demonstração, aguarda o preenchimento do histórico
    e captura todas as páginas do aplicativo nos temas escuro e claro usando UI Automation e PrintWindow.
#>
param(
    [int]$WarmupSeconds = 60,
    [bool]$CaptureRadarFrames = $true,
    [switch]$LightOnly
)

$ErrorActionPreference = 'Stop'
$RepoRoot = Split-Path -Parent $PSScriptRoot
$ProjDir = Join-Path $RepoRoot 'src\WiFiInspector'
$OutDir = Join-Path $RepoRoot 'docs\images'
$RadarDir = Join-Path $env:TEMP 'wifi-inspector-radar-frames'
$AppxLayout = Join-Path $env:USERPROFILE '.winapp-layout\wifiinspector-debug-x64'

New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
if ($CaptureRadarFrames) {
    New-Item -ItemType Directory -Path $RadarDir -Force | Out-Null
}

# Load UIAutomation assemblies from WindowsDesktop shared framework
$desktopRuntime = Get-ChildItem "C:\Program Files\dotnet\shared\Microsoft.WindowsDesktop.App\*" -Directory |
    Sort-Object { [version]($_.Name -replace '-.*$','') } | Select-Object -Last 1
if (-not $desktopRuntime) {
    throw "Runtime Microsoft.WindowsDesktop.App não encontrado."
}
Add-Type -Path (Join-Path $desktopRuntime.FullName 'UIAutomationTypes.dll')
Add-Type -Path (Join-Path $desktopRuntime.FullName 'UIAutomationClient.dll')
Add-Type -AssemblyName System.Drawing.Common

Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;

public static class Win32Capture
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left, Top, Right, Bottom;
        public int Width => Right - Left;
        public int Height => Bottom - Top;
    }

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);

    [DllImport("dwmapi.dll")]
    public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

    public const uint SWP_SHOWWINDOW = 0x0040;
    public const uint PW_RENDERFULLCONTENT = 0x00000002;
    public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;

    public static void ResizeToVisible(IntPtr hwnd, int x, int y, int targetW, int targetH)
    {
        ShowWindow(hwnd, 9); // SW_RESTORE
        SetForegroundWindow(hwnd);
        GetWindowRect(hwnd, out RECT win);
        if (DwmGetWindowAttribute(hwnd, DWMWA_EXTENDED_FRAME_BOUNDS, out RECT frame, Marshal.SizeOf<RECT>()) == 0 && frame.Width > 0)
        {
            int borderW = win.Width - frame.Width;
            int borderH = win.Height - frame.Height;
            SetWindowPos(hwnd, IntPtr.Zero, x, y, targetW + borderW, targetH + borderH, SWP_SHOWWINDOW);
        }
        else
        {
            SetWindowPos(hwnd, IntPtr.Zero, x, y, targetW, targetH, SWP_SHOWWINDOW);
        }
    }
}
"@

function Capture-AppWindow {
    param(
        [IntPtr]$Hwnd,
        [string]$OutputPath
    )
    $win = New-Object Win32Capture+RECT
    [void][Win32Capture]::GetWindowRect($Hwnd, [ref]$win)
    if ($win.Width -le 0 -or $win.Height -le 0) {
        throw "Dimensões da janela inválidas."
    }

    $fullBmp = [System.Drawing.Bitmap]::new($win.Width, $win.Height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
        $g = [System.Drawing.Graphics]::FromImage($fullBmp)
        try {
            $hdc = $g.GetHdc()
            try {
                [void][Win32Capture]::PrintWindow($Hwnd, $hdc, [Win32Capture]::PW_RENDERFULLCONTENT)
            } finally {
                $g.ReleaseHdc($hdc)
            }
        } finally {
            $g.Dispose()
        }

        $frame = New-Object Win32Capture+RECT
        $hr = [Win32Capture]::DwmGetWindowAttribute($Hwnd, [Win32Capture]::DWMWA_EXTENDED_FRAME_BOUNDS, [ref]$frame, [System.Runtime.InteropServices.Marshal]::SizeOf($frame))
        if ($hr -eq 0 -and $frame.Width -gt 0 -and $frame.Height -gt 0 -and ($frame.Width -lt $win.Width -or $frame.Height -lt $win.Height)) {
            $cropX = [Math]::Max(0, $frame.Left - $win.Left)
            $cropY = [Math]::Max(0, $frame.Top - $win.Top)
            $cropW = [Math]::Min($frame.Width, $win.Width - $cropX)
            $cropH = [Math]::Min($frame.Height, $win.Height - $cropY)
            $rect = [System.Drawing.Rectangle]::new($cropX, $cropY, $cropW, $cropH)
            $cropped = $fullBmp.Clone($rect, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
            try {
                $cropped.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
            } finally {
                $cropped.Dispose()
            }
        } else {
            $fullBmp.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
        }
    } finally {
        $fullBmp.Dispose()
    }
}

function Find-AppWindow {
    param([int]$TimeoutSeconds = 45)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $cond = [System.Windows.Automation.PropertyCondition]::new(
        [System.Windows.Automation.AutomationElement]::NameProperty,
        "Wi-Fi Inspector"
    )
    while ((Get-Date) -lt $deadline) {
        $win = [System.Windows.Automation.AutomationElement]::RootElement.FindFirst(
            [System.Windows.Automation.TreeScope]::Children,
            $cond
        )
        if ($null -ne $win -and $win.Current.NativeWindowHandle -ne 0) {
            return $win
        }
        Start-Sleep -Milliseconds 500
    }
    throw "Janela 'Wi-Fi Inspector' não encontrada dentro do tempo limite."
}

function Find-ById {
    param(
        [System.Windows.Automation.AutomationElement]$Root,
        [string]$AutomationId
    )
    $cond = [System.Windows.Automation.PropertyCondition]::new(
        [System.Windows.Automation.AutomationElement]::AutomationIdProperty,
        $AutomationId
    )
    return $Root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
}

function Find-ByName {
    param(
        [System.Windows.Automation.AutomationElement]$Root,
        [string]$Name,
        [System.Windows.Automation.ControlType]$ControlType = $null
    )
    $nameCond = [System.Windows.Automation.PropertyCondition]::new(
        [System.Windows.Automation.AutomationElement]::NameProperty,
        $Name
    )
    if ($null -ne $ControlType) {
        $typeCond = [System.Windows.Automation.PropertyCondition]::new(
            [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
            $ControlType
        )
        $cond = [System.Windows.Automation.AndCondition]::new($nameCond, $typeCond)
    } else {
        $cond = $nameCond
    }
    return $Root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
}

function Select-Element {
    param([System.Windows.Automation.AutomationElement]$Element)
    if ($null -eq $Element) { throw "Elemento UIA nulo para Select-Element." }
    $selPattern = $null
    if ($Element.TryGetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern, [ref]$selPattern)) {
        ([System.Windows.Automation.SelectionItemPattern]$selPattern).Select()
        return
    }
    $invPattern = $null
    if ($Element.TryGetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern, [ref]$invPattern)) {
        ([System.Windows.Automation.InvokePattern]$invPattern).Invoke()
        return
    }
    throw "Elemento '$($Element.Current.Name)' não suporta SelectionItemPattern nem InvokePattern."
}

function Invoke-Element {
    param([System.Windows.Automation.AutomationElement]$Element)
    if ($null -eq $Element) { throw "Elemento UIA nulo para Invoke-Element." }
    $invPattern = $null
    if ($Element.TryGetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern, [ref]$invPattern)) {
        ([System.Windows.Automation.InvokePattern]$invPattern).Invoke()
        return
    }
    Select-Element -Element $Element
}

function Set-ToggleState {
    param(
        [System.Windows.Automation.AutomationElement]$Element,
        [bool]$DesiredOn
    )
    if ($null -eq $Element) { throw "ToggleSwitch não encontrado." }
    $togPattern = $null
    if ($Element.TryGetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern, [ref]$togPattern)) {
        $tp = [System.Windows.Automation.TogglePattern]$togPattern
        $isOn = ($tp.Current.ToggleState -eq [System.Windows.Automation.ToggleState]::On)
        if ($isOn -ne $DesiredOn) {
            $tp.Toggle()
        }
    }
}

function Select-NavPage {
    param(
        [System.Windows.Automation.AutomationElement]$Win,
        [string]$PageName
    )
    if ($PageName -eq 'Settings') {
        $item = Find-ById -Root $Win -AutomationId 'SettingsItem'
        if (-not $item) { $item = Find-ByName -Root $Win -Name 'Configurações' }
        if (-not $item) { $item = Find-ByName -Root $Win -Name 'Settings' }
    } else {
        $nav = Find-ById -Root $Win -AutomationId 'Nav'
        $searchRoot = if ($nav) { $nav } else { $Win }
        $item = Find-ByName -Root $searchRoot -Name $PageName -ControlType ([System.Windows.Automation.ControlType]::ListItem)
        if (-not $item) {
            $item = Find-ByName -Root $searchRoot -Name $PageName
        }
    }
    if (-not $item) { throw "Item de navegação '$PageName' não encontrado." }
    Select-Element -Element $item
    Start-Sleep -Seconds 2
}

# Encerrar instância anterior, se houver (exceto em -LightOnly se já estiver aberta)
if (-not $LightOnly -or -not (Get-Process -Name 'WiFiInspector' -ErrorAction SilentlyContinue)) {
    Get-Process -Name 'WiFiInspector' -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep -Seconds 1
    Write-Host "Iniciando Wi-Fi Inspector via winapp run..."
    winapp run $ProjDir --detach --json --devtools off --output-appx-directory $AppxLayout | Out-Null
}

$win = Find-AppWindow -TimeoutSeconds 45
$hwnd = [IntPtr]$win.Current.NativeWindowHandle
Write-Host "Janela encontrada (HWND = $hwnd). Redimensionando para 1440x900..."
[Win32Capture]::ResizeToVisible($hwnd, 60, 40, 1440, 900)
Start-Sleep -Seconds 1

if (-not $LightOnly) {
# 1. Ir para Configurações, ativar Modo Demonstração e Tema Escuro
Write-Host "Ativando modo demonstração e tema escuro em Configurações..."
Select-NavPage -Win $win -PageName 'Settings'

$demoToggle = Find-ById -Root $win -AutomationId 'DemoToggle'
Set-ToggleState -Element $demoToggle -DesiredOn $true
Start-Sleep -Milliseconds 500

$darkRadio = Find-ByName -Root $win -Name 'Escuro' -ControlType ([System.Windows.Automation.ControlType]::RadioButton)
if ($darkRadio) { Select-Element -Element $darkRadio }
Start-Sleep -Seconds 1

# Capturar settings.png (tema escuro, com Modo demonstração ligado)
$settingsPath = Join-Path $OutDir 'settings.png'
Capture-AppWindow -Hwnd $hwnd -OutputPath $settingsPath
Write-Host "Capturado: $settingsPath"

# 2. Ir para Visão geral e aguardar WarmupSeconds para o histórico de sinal acumular pontos ao vivo
Select-NavPage -Win $win -PageName 'Visão geral'
if ($WarmupSeconds -gt 0) {
    Write-Host "Aguardando $WarmupSeconds segundos em modo demonstração para acumular pontos de histórico..."
    Start-Sleep -Seconds $WarmupSeconds
}

# Capturar dashboard.png
$dashboardPath = Join-Path $OutDir 'dashboard.png'
Capture-AppWindow -Hwnd $hwnd -OutputPath $dashboardPath
Write-Host "Capturado: $dashboardPath"

# Capturar 30 quadros consecutivos a 5 fps (~6 s) para radar.gif
if ($CaptureRadarFrames) {
    Write-Host "Capturando 30 quadros da Visão geral a 5 fps para radar.gif..."
    for ($i = 0; $i -lt 30; $i++) {
        $framePath = Join-Path $RadarDir ("frame_{0:D2}.png" -f $i)
        Capture-AppWindow -Hwnd $hwnd -OutputPath $framePath
        Start-Sleep -Milliseconds 200
    }
}

# 3. Página Redes (selecionar primeira linha da lista)
Select-NavPage -Win $win -PageName 'Redes'
$list = Find-ById -Root $win -AutomationId 'List'
if ($list) {
    $firstRow = $list.FindFirst(
        [System.Windows.Automation.TreeScope]::Children,
        [System.Windows.Automation.PropertyCondition]::new(
            [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
            [System.Windows.Automation.ControlType]::ListItem
        )
    )
    if ($firstRow) {
        Select-Element -Element $firstRow
        Start-Sleep -Seconds 1
    }
}
$networksPath = Join-Path $OutDir 'networks.png'
Capture-AppWindow -Hwnd $hwnd -OutputPath $networksPath
Write-Host "Capturado: $networksPath"

# 4. Página Histórico de sinal
Select-NavPage -Win $win -PageName 'Histórico de sinal'
$historyPath = Join-Path $OutDir 'history.png'
Capture-AppWindow -Hwnd $hwnd -OutputPath $historyPath
Write-Host "Capturado: $historyPath"

# 5. Página Canais (2,4 GHz e 5 GHz)
Select-NavPage -Win $win -PageName 'Canais'
$bandBar = Find-ById -Root $win -AutomationId 'BandBar'
$barRoot = if ($bandBar) { $bandBar } else { $win }
$tab24 = Find-ByName -Root $barRoot -Name '2,4 GHz'
if ($tab24) {
    Select-Element -Element $tab24
    Start-Sleep -Seconds 1
}
$ch24Path = Join-Path $OutDir 'channels-24.png'
Capture-AppWindow -Hwnd $hwnd -OutputPath $ch24Path
Write-Host "Capturado: $ch24Path"

$tab5 = Find-ByName -Root $barRoot -Name '5 GHz'
if ($tab5) {
    Select-Element -Element $tab5
    Start-Sleep -Seconds 2
}
$ch5Path = Join-Path $OutDir 'channels-5.png'
Capture-AppWindow -Hwnd $hwnd -OutputPath $ch5Path
Write-Host "Capturado: $ch5Path"

# 6. Página Localizar AP (rede conectada selecionada e som desligado)
Select-NavPage -Win $win -PageName 'Localizar AP'
$soundToggle = Find-ById -Root $win -AutomationId 'SoundToggle'
if ($soundToggle) {
    Set-ToggleState -Element $soundToggle -DesiredOn $false
}
$targetBox = Find-ById -Root $win -AutomationId 'TargetBox'
if ($targetBox) {
    try {
        $expPattern = $null
        if ($targetBox.TryGetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern, [ref]$expPattern)) {
            $ec = [System.Windows.Automation.ExpandCollapsePattern]$expPattern
            $ec.Expand()
            Start-Sleep -Milliseconds 400
            $firstChoice = $targetBox.FindFirst(
                [System.Windows.Automation.TreeScope]::Descendants,
                [System.Windows.Automation.PropertyCondition]::new(
                    [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
                    [System.Windows.Automation.ControlType]::ListItem
                )
            )
            if ($firstChoice) {
                try { Select-Element -Element $firstChoice } catch { }
            }
            $ec.Collapse()
        }
    } catch { }
}
Start-Sleep -Seconds 1
$locatePath = Join-Path $OutDir 'locate.png'
Capture-AppWindow -Hwnd $hwnd -OutputPath $locatePath
Write-Host "Capturado: $locatePath"

# 7. Página Testes (clicar em Iniciar teste e aguardar conclusão)
Select-NavPage -Win $win -PageName 'Testes'
$runBtn = Find-ById -Root $win -AutomationId 'RunButton'
if ($runBtn) { Invoke-Element -Element $runBtn }
$speedBtn = Find-ById -Root $win -AutomationId 'SpeedButton'
if ($speedBtn) { Invoke-Element -Element $speedBtn }
$ipBtn = Find-ById -Root $win -AutomationId 'IpButton'
if ($ipBtn) { Invoke-Element -Element $ipBtn }
Start-Sleep -Seconds 3
$testsPath = Join-Path $OutDir 'tests.png'
Capture-AppWindow -Hwnd $hwnd -OutputPath $testsPath
Write-Host "Capturado: $testsPath"
}

# 8. Alternar para Tema Claro e capturar dashboard-light.png e networks-light.png
Write-Host "Alternando para o tema claro..."
Select-NavPage -Win $win -PageName 'Settings'
$demoToggleLight = Find-ById -Root $win -AutomationId 'DemoToggle'
if ($demoToggleLight) { Set-ToggleState -Element $demoToggleLight -DesiredOn $true }
$lightRadio = Find-ByName -Root $win -Name 'Claro' -ControlType ([System.Windows.Automation.ControlType]::RadioButton)
if ($lightRadio) { Select-Element -Element $lightRadio }
Start-Sleep -Seconds 1

Select-NavPage -Win $win -PageName 'Visão geral'
$dashLightPath = Join-Path $OutDir 'dashboard-light.png'
Capture-AppWindow -Hwnd $hwnd -OutputPath $dashLightPath
Write-Host "Capturado: $dashLightPath"

Select-NavPage -Win $win -PageName 'Redes'
$listLight = Find-ById -Root $win -AutomationId 'List'
if ($listLight) {
    $firstRowLight = $listLight.FindFirst(
        [System.Windows.Automation.TreeScope]::Children,
        [System.Windows.Automation.PropertyCondition]::new(
            [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
            [System.Windows.Automation.ControlType]::ListItem
        )
    )
    if ($firstRowLight) {
        Select-Element -Element $firstRowLight
        Start-Sleep -Seconds 1
    }
}
$netLightPath = Join-Path $OutDir 'networks-light.png'
Capture-AppWindow -Hwnd $hwnd -OutputPath $netLightPath
Write-Host "Capturado: $netLightPath"

# Restaurar tema padrão do sistema e desligar modo demonstração antes de fechar
Select-NavPage -Win $win -PageName 'Settings'
$sysRadio = Find-ByName -Root $win -Name 'Usar configuração do sistema' -ControlType ([System.Windows.Automation.ControlType]::RadioButton)
if ($sysRadio) { Select-Element -Element $sysRadio }
$demoToggleEnd = Find-ById -Root $win -AutomationId 'DemoToggle'
if ($demoToggleEnd) { Set-ToggleState -Element $demoToggleEnd -DesiredOn $false }
Start-Sleep -Milliseconds 500

Get-Process -Name 'WiFiInspector' -ErrorAction SilentlyContinue | Stop-Process -Force
Write-Host "Capturas concluídas com sucesso!" -ForegroundColor Green
