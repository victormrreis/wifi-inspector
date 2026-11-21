# Instala o Wi-Fi Inspector 2.0: confia no certificado do pacote e instala o MSIX.
# Uso: clique com o botão direito > "Executar com o PowerShell" (pede permissão de administrador).
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Start-Process powershell -Verb RunAs -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$($MyInvocation.MyCommand.Path)`""
    exit
}

Write-Host "1/3  Confiando no certificado do Wi-Fi Inspector (Pessoas Confiáveis do computador)..."
Import-Certificate -FilePath (Join-Path $here 'WiFiInspector.cer') -CertStoreLocation Cert:\LocalMachine\TrustedPeople | Out-Null

$existing = Get-AppxPackage -Name 'WiFiInspector.Win11' -AllUsers -ErrorAction SilentlyContinue
if ($existing -and $existing.SignatureKind -eq 'Developer') {
    $answer = Read-Host "2/3  Há uma versão de desenvolvimento instalada. Remover para instalar a versão assinada? (S/N)"
    if ($answer -notmatch '^[sS]') { Write-Host "Cancelado."; pause; exit 1 }
    $existing | Remove-AppxPackage -AllUsers
} else {
    Write-Host "2/3  Nenhuma versão de desenvolvimento encontrada."
}

Write-Host "3/3  Instalando o pacote..."
Add-AppxPackage -Path (Join-Path $here 'WiFiInspector_2.0.0.0_x64.msix') -ForceUpdateFromAnyVersion
Write-Host "`nPronto! Abra 'Wi-Fi Inspector' pelo Menu Iniciar." -ForegroundColor Green
pause
